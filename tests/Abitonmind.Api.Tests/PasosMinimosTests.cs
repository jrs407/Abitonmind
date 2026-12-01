using System.Net;
using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Abitonmind.Api.Tests;

public class PasosMinimosTests(AbitonmindFactory api) : IClassFixture<AbitonmindFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    /// <summary>
    /// Crear un paso da 201, y empieza con 0 repeticiones.
    /// </summary>
    [Fact]
    public async Task Crear_Da201_ConCeroRepeticiones()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/pasosminimos", Meditar(), _ct);
        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(0, paso!.Repeticion);
    }

    /// <summary>
    /// Crear dos veces el mismo paso da 201 y 200, y solo hay uno.
    /// </summary>
    [Fact]
    public async Task Crear_DosVeces_Da201Y200_YSoloHayUno()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarPasoMinimoDto meditar = Meditar();

        HttpResponseMessage primera = await cliente.PostAsJsonAsync("/api/pasosminimos", meditar, _ct);
        HttpResponseMessage segunda = await cliente.PostAsJsonAsync("/api/pasosminimos", meditar, _ct);
        List<PasoMinimoDto>? pasos = await cliente.GetFromJsonAsync<List<PasoMinimoDto>>("/api/pasosminimos", _ct);

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Single(pasos!, p => p.Id == meditar.Id);
    }

    /// <summary>
    /// Crear con el id de un paso de otro usuario da 409, y el de ese usuario no cambia.
    /// </summary>
    [Fact]
    public async Task Crear_ConElIdDeOtroUsuario_Da409_YNoCambiaElSuyo()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        GuardarPasoMinimoDto meditar = Meditar();
        await CrearAsync(ana, meditar);

        HttpResponseMessage respuesta = await luis.PostAsJsonAsync("/api/pasosminimos", meditar with { Nombre = "Estirar" }, _ct);
        PasoMinimoDto? deAna = await ana.GetFromJsonAsync<PasoMinimoDto>($"/api/pasosminimos/{meditar.Id}", _ct);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.IdOcupado, problema?.Type);
        Assert.Equal("Meditar", deAna!.Nombre);
    }

    /// <summary>
    /// Ana y Luis crean a la vez el mismo id, cinco veces cada uno: un 201, cuatro 200 y cinco 409.
    /// </summary>
    [Fact]
    public async Task Crear_ALaVez_Da201_200Y409()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        GuardarPasoMinimoDto meditar = Meditar();

        IEnumerable<Task<HttpResponseMessage>> deAna = Enumerable.Range(0, 5).Select(_ => ana.PostAsJsonAsync("/api/pasosminimos", meditar, _ct));
        IEnumerable<Task<HttpResponseMessage>> deLuis = Enumerable.Range(0, 5).Select(_ => luis.PostAsJsonAsync("/api/pasosminimos", meditar with { Nombre = "Estirar" }, _ct));
        HttpResponseMessage[] respuestas = await Task.WhenAll(deAna.Concat(deLuis));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(5, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    /// <summary>
    /// Los espacios del principio y del final no se guardan, y un texto con solo espacios queda en null.
    /// El máximo se cuenta sin esos espacios: un nombre de 100 con espacios alrededor da 201.
    /// </summary>
    [Fact]
    public async Task Crear_ConEspaciosEnLosExtremos_SeGuardaSinEllos()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        string nombre = new string('a', 100);

        // Con "with", los textos llegan a la API tal cual, con sus espacios.
        GuardarPasoMinimoDto datos = Meditar() with { Nombre = $"  {nombre}  ", Descripcion = "   ", Preparacion = "  Sentarse  " };
        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/pasosminimos", datos, _ct);
        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(nombre, paso!.Nombre);
        Assert.Null(paso.Descripcion);
        Assert.Equal("Sentarse", paso.Preparacion);
    }

    /// <summary>
    /// Cada + y cada − responde con las repeticiones que quedan.
    /// </summary>
    [Fact]
    public async Task SumarTresYRestarUna_RespondenUnoDosTresYDos()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        Guid id = await CrearAsync(cliente, Meditar());

        int[] repeticiones =
        [
            await RepeticionesTrasAsync(cliente, id, "sumar"),
            await RepeticionesTrasAsync(cliente, id, "sumar"),
            await RepeticionesTrasAsync(cliente, id, "sumar"),
            await RepeticionesTrasAsync(cliente, id, "restar"),
        ];

        Assert.Equal([1, 2, 3, 2], repeticiones);
    }

    /// <summary>
    /// Restar con 0 da 200, y se queda en 0.
    /// </summary>
    [Fact]
    public async Task Restar_ConCero_Da200_YSigueEnCero()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        Guid id = await CrearAsync(cliente, Meditar());

        HttpResponseMessage respuesta = await cliente.PostAsync($"/api/pasosminimos/{id}/restar", null, _ct);
        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(0, paso!.Repeticion);
    }

    /// <summary>
    /// Editar el nombre no toca las repeticiones.
    /// </summary>
    [Fact]
    public async Task EditarNombre_NoCambiaLasRepeticiones()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarPasoMinimoDto meditar = Meditar();
        Guid id = await CrearAsync(cliente, meditar);
        await RepeticionesTrasAsync(cliente, id, "sumar");
        await RepeticionesTrasAsync(cliente, id, "sumar");

        (await EditarAsync(cliente, id, meditar with { Nombre = "Meditar 5 minutos" })).EnsureSuccessStatusCode();
        PasoMinimoDto? visto = await cliente.GetFromJsonAsync<PasoMinimoDto>($"/api/pasosminimos/{id}", _ct);

        Assert.Equal(2, visto!.Repeticion);
    }

    /// <summary>
    /// Editar con un id en el cuerpo distinto al de la ruta da 400.
    /// </summary>
    [Fact]
    public async Task Editar_ConOtroIdEnElCuerpo_Da400()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarPasoMinimoDto meditar = Meditar();
        await CrearAsync(cliente, meditar);

        HttpResponseMessage respuesta = await EditarAsync(cliente, meditar.Id, meditar with { Id = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.IdDistinto, problema?.Type);
    }

    /// <summary>
    /// Pasos que la API no tiene que aceptar, cada uno con el campo que tiene que fallar.
    /// </summary>
    public static TheoryData<GuardarPasoMinimoDto, string> PasosNoValidos =>
    [
        (Meditar() with { Nombre = "" }, "Nombre"),
        (Meditar() with { ColorPasoMinimo = (ColorEtiqueta)99 }, "ColorPasoMinimo"),
        (Meditar() with { Id = Guid.Empty }, "Id"),
    ];

    /// <summary>
    /// Crear un paso no válido da 400, y la respuesta dice qué campo es el que falla.
    /// </summary>
    [Theory]
    [MemberData(nameof(PasosNoValidos))]
    public async Task Crear_NoValido_DiceQueCampoFalla(GuardarPasoMinimoDto datos, string campo)
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/pasosminimos", datos, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        HttpValidationProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(_ct);
        Assert.Contains(campo, problema!.Errors.Keys);
    }

    /// <summary>
    /// Otro usuario no puede ver ni sumar el paso del primero: 404 y 404.
    /// </summary>
    [Fact]
    public async Task OtroUsuario_NoPuedeTocarElPaso_Da404()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        Guid id = await CrearAsync(ana, Meditar());

        HttpResponseMessage[] respuestas =
        [
            await luis.GetAsync($"/api/pasosminimos/{id}", _ct),
            await luis.PostAsync($"/api/pasosminimos/{id}/sumar", null, _ct),
        ];

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    /// <summary>
    /// Eliminar da 204. Después, pedirlo y sumarle dan 404, y no sale en la lista.
    /// </summary>
    [Fact]
    public async Task Eliminar_Da204_YYaNoSeVe()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        Guid id = await CrearAsync(cliente, Meditar());

        HttpResponseMessage respuesta = await cliente.DeleteAsync($"/api/pasosminimos/{id}", _ct);
        HttpResponseMessage[] despues =
        [
            await cliente.GetAsync($"/api/pasosminimos/{id}", _ct),
            await cliente.PostAsync($"/api/pasosminimos/{id}/sumar", null, _ct),
        ];
        List<PasoMinimoDto>? pasos = await cliente.GetFromJsonAsync<List<PasoMinimoDto>>("/api/pasosminimos", _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.All(despues, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.DoesNotContain(pasos!, p => p.Id == id);
    }

    /// <summary>
    /// Un paso válido. Cada test cambia solo lo que le interesa, con "with".
    /// </summary>
    private static GuardarPasoMinimoDto Meditar()
    {
        return new GuardarPasoMinimoDto(Guid.NewGuid(), "Meditar", null, null, null);
    }

    /// <summary>
    /// Crea un paso y devuelve su id.
    /// </summary>
    private async Task<Guid> CrearAsync(HttpClient cliente, GuardarPasoMinimoDto datos)
    {
        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/pasosminimos", datos, _ct);
        respuesta.EnsureSuccessStatusCode();

        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        return paso!.Id;
    }

    /// <summary>
    /// Edita un paso que nadie más ha tocado: pide su versión y lo edita con ella. Devuelve la respuesta.
    /// </summary>
    private async Task<HttpResponseMessage> EditarAsync(HttpClient cliente, Guid id, GuardarPasoMinimoDto datos)
    {
        PasoMinimoDto? paso = await cliente.GetFromJsonAsync<PasoMinimoDto>($"/api/pasosminimos/{id}", _ct);

        return await cliente.EnviarConVersionAsync(HttpMethod.Put, $"/api/pasosminimos/{id}", datos, paso!.Version);
    }

    /// <summary>
    /// Pulsa + ("sumar") o − ("restar") y devuelve las repeticiones de la respuesta.
    /// </summary>
    private async Task<int> RepeticionesTrasAsync(HttpClient cliente, Guid id, string accion)
    {
        HttpResponseMessage respuesta = await cliente.PostAsync($"/api/pasosminimos/{id}/{accion}", null, _ct);
        respuesta.EnsureSuccessStatusCode();

        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        return paso!.Repeticion;
    }
}
