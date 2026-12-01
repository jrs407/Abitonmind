using System.Net;
using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static Abitonmind.Api.Tests.HabitosDePrueba;

namespace Abitonmind.Api.Tests;

public class HabitosTests(AbitonmindFactory api) : IClassFixture<AbitonmindFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    /// <summary>
    /// Sin token, la API responde 401, y con un ProblemDetails.
    /// </summary>
    [Fact]
    public async Task Listar_SinSesion_Da401ConProblemDetails()
    {
        HttpClient cliente = api.CreateClient();

        HttpResponseMessage respuesta = await cliente.GetAsync("/api/habitos", _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>
    /// Crear da 201 con la ruta del hábito, y al pedirlo sale igual.
    /// </summary>
    [Fact]
    public async Task Crear_Da201_YLuegoSeVeIgual()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage creado = await cliente.PostAsJsonAsync("/api/habitos", HabitoValido("Leer"), _ct);
        HabitoDto? habito = await creado.Content.ReadFromJsonAsync<HabitoDto>(_ct);
        HabitoDto? visto = await cliente.GetFromJsonAsync<HabitoDto>($"/api/habitos/{habito!.Id}", _ct);

        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        Assert.Equal($"/api/habitos/{habito.Id}", creado.Headers.Location?.ToString());
        Assert.Equal(habito, visto);
    }

    /// <summary>
    /// Crear dos veces el mismo hábito da 201 y 200, y solo hay uno.
    /// </summary>
    [Fact]
    public async Task Crear_DosVeces_Da201Y200_YSoloHayUno()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");

        HttpResponseMessage primera = await cliente.PostAsJsonAsync("/api/habitos", leer, _ct);
        HttpResponseMessage segunda = await cliente.PostAsJsonAsync("/api/habitos", leer, _ct);
        List<HabitoDto>? habitos = await cliente.GetFromJsonAsync<List<HabitoDto>>("/api/habitos", _ct);

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Single(habitos!, h => h.Id == leer.Id);
    }

    /// <summary>
    /// Crear con el id de un hábito de otro usuario da 409, y el de ese usuario no cambia.
    /// </summary>
    [Fact]
    public async Task Crear_ConElIdDeOtroUsuario_Da409_YNoCambiaElSuyo()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");
        await ana.CrearHabitoAsync(leer);

        HttpResponseMessage respuesta = await luis.PostAsJsonAsync("/api/habitos", leer with { Nombre = "Correr" }, _ct);
        HabitoDto? deAna = await ana.GetFromJsonAsync<HabitoDto>($"/api/habitos/{leer.Id}", _ct);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.IdOcupado, problema?.Type);
        Assert.Equal("Leer", deAna!.Nombre);
    }

    /// <summary>
    /// Ana y Luis crean a la vez el mismo id, cinco veces cada uno: un 201, cuatro 200 y cinco 409.
    /// </summary>
    [Fact]
    public async Task Crear_ALaVez_Da201_200Y409()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");

        IEnumerable<Task<HttpResponseMessage>> deAna = Enumerable.Range(0, 5).Select(_ => ana.PostAsJsonAsync("/api/habitos", leer, _ct));
        IEnumerable<Task<HttpResponseMessage>> deLuis = Enumerable.Range(0, 5).Select(_ => luis.PostAsJsonAsync("/api/habitos", leer with { Nombre = "Correr" }, _ct));
        HttpResponseMessage[] respuestas = await Task.WhenAll(deAna.Concat(deLuis));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(5, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    /// <summary>
    /// Hábitos que la API no tiene que aceptar, cada uno con el campo que tiene que fallar.
    /// </summary>
    public static TheoryData<GuardarHabitoDto, string> HabitosNoValidos =>
    [
        (HabitoValido(""), "Nombre"),
        (HabitoValido("   "), "Nombre"),
        (HabitoValido(new string('a', 101)), "Nombre"),
        (HabitoValido("Leer") with { Descripcion = new string('a', 256) }, "Descripcion"),
        (HabitoValido("Leer") with { Preparacion = new string('a', 101) }, "Preparacion"),
        (HabitoValido("Leer") with { ColorHabito = (ColorEtiqueta)99 }, "ColorHabito"),
        (HabitoValido("Leer") with { ColorHabito = (ColorEtiqueta)0 }, "ColorHabito"),
        (HabitoValido("Leer") with { Tipo = (TipoHabito)7 }, "Tipo"),
        (HabitoValido("Leer") with { Dias = (DiasSemana)128 }, "Dias"),
        (HabitoValido("Leer") with { Recordatorio = true }, "Recordatorio"),
        (HabitoValido("Leer") with { Id = Guid.Empty }, "Id"),
    ];

    /// <summary>
    /// Crear un hábito no válido da 400, y la respuesta dice qué campo es el que falla.
    /// </summary>
    [Theory]
    [MemberData(nameof(HabitosNoValidos))]
    public async Task Crear_NoValido_DiceQueCampoFalla(GuardarHabitoDto datos, string campo)
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/habitos", datos, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        HttpValidationProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(_ct);
        Assert.Contains(campo, problema!.Errors.Keys);
    }

    /// <summary>
    /// Hábitos en el límite de lo permitido, que la API sí tiene que aceptar.
    /// </summary>
    public static TheoryData<GuardarHabitoDto> HabitosValidos =>
    [
        HabitoValido("Leer") with { Dias = DiasSemana.Ninguno },
        HabitoValido("Leer") with { Dias = DiasSemana.Todos },
        HabitoValido("Leer") with { ColorHabito = ColorEtiqueta.Color1 },
        HabitoValido("Leer") with { Hora = new TimeOnly(21, 30), Recordatorio = true },
    ];

    /// <summary>
    /// Crear un hábito válido da 201, también sin días.
    /// </summary>
    [Theory]
    [MemberData(nameof(HabitosValidos))]
    public async Task Crear_Valido_Da201(GuardarHabitoDto datos)
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/habitos", datos, _ct);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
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
        GuardarHabitoDto datos = HabitoValido("Leer") with { Nombre = $"  {nombre}  ", Descripcion = "   ", Preparacion = "  Abrir el libro  " };
        HttpResponseMessage creado = await cliente.PostAsJsonAsync("/api/habitos", datos, _ct);
        HabitoDto? habito = await creado.Content.ReadFromJsonAsync<HabitoDto>(_ct);

        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        Assert.Equal(nombre, habito!.Nombre);
        Assert.Null(habito.Descripcion);
        Assert.Equal("Abrir el libro", habito.Preparacion);
    }

    /// <summary>
    /// Otro usuario no puede ver, editar, eliminar ni marcar el hábito del primero: 404 en las cuatro.
    /// </summary>
    [Fact]
    public async Task OtroUsuario_NoPuedeTocarElHabito_Da404()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");
        Guid id = await ana.CrearHabitoAsync(leer);
        string ruta = $"/api/habitos/{id}";
        HabitoDto queVeAna = await ana.VerHabitoAsync(id);

        HttpResponseMessage[] respuestas =
        [
            await luis.GetAsync(ruta, _ct),
            await luis.EnviarConVersionAsync(HttpMethod.Put, ruta, leer with { Nombre = "Cambiado por otro usuario" }, queVeAna.Version),
            await luis.DeleteAsync(ruta, _ct),
            await luis.PutAsync($"{ruta}/registros/2026-11-15", null, _ct),
        ];

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    /// <summary>
    /// Otro usuario lista sus hábitos: 200, y no ve los del primero.
    /// </summary>
    [Fact]
    public async Task OtroUsuario_ListaSusHabitos_Da200YVacia()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        await ana.CrearHabitoAsync(HabitoValido("Leer"));

        HttpResponseMessage respuesta = await luis.GetAsync("/api/habitos", _ct);
        List<HabitoDto>? deLuis = await respuesta.Content.ReadFromJsonAsync<List<HabitoDto>>(_ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Empty(deLuis!);
    }

    /// <summary>
    /// Editar el nombre da 200, y al pedirlo sale el nombre nuevo.
    /// </summary>
    [Fact]
    public async Task EditarNombre_Da200_YSaleElNuevo()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");
        Guid id = await cliente.CrearHabitoAsync(leer);

        HttpResponseMessage respuesta = await cliente.EditarHabitoAsync(id, leer with { Nombre = "Leer 10 páginas" });
        HabitoDto? visto = await cliente.GetFromJsonAsync<HabitoDto>($"/api/habitos/{id}", _ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Leer 10 páginas", visto!.Nombre);
    }

    /// <summary>
    /// Editar con un id en el cuerpo distinto al de la ruta da 400.
    /// </summary>
    [Fact]
    public async Task Editar_ConOtroIdEnElCuerpo_Da400()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");
        await cliente.CrearHabitoAsync(leer);

        HttpResponseMessage respuesta = await cliente.EditarHabitoAsync(leer.Id, leer with { Id = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.IdDistinto, problema?.Type);
    }

    /// <summary>
    /// Eliminar da 204. Después, pedirlo da 404 y no sale en la lista.
    /// </summary>
    [Fact]
    public async Task Eliminar_Da204_YYaNoSeVe()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        Guid id = await cliente.CrearHabitoAsync(HabitoValido("Leer"));

        HttpResponseMessage respuesta = await cliente.DeleteAsync($"/api/habitos/{id}", _ct);
        HttpResponseMessage pedido = await cliente.GetAsync($"/api/habitos/{id}", _ct);
        List<HabitoDto>? habitos = await cliente.GetFromJsonAsync<List<HabitoDto>>("/api/habitos", _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, pedido.StatusCode);
        Assert.DoesNotContain(habitos!, h => h.Id == id);
    }

    /// <summary>
    /// Pedir un hábito que no existe da 404.
    /// </summary>
    [Fact]
    public async Task Pedir_NoExiste_Da404()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.GetAsync($"/api/habitos/{Guid.NewGuid()}", _ct);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
