using System.Net;
using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Abitonmind.Api.Tests;

public class UsuarioTests(AbitonmindFactory api) : IClassFixture<AbitonmindFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    /// <summary>
    /// Una identidad de 255 caracteres justos se guarda, y al pedirla sale igual.
    /// </summary>
    [Fact]
    public async Task Identidad_De255_Da200_YSaleIgual()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        string texto = new('a', 255);

        HttpResponseMessage respuesta = await EditarIdentidadAsync(cliente, new GuardarIdentidadDto(texto));
        IdentidadDto? vista = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(texto, vista!.Identidad);
    }

    /// <summary>
    /// Una identidad de 256 caracteres no se guarda: 400, y la respuesta dice que falla la identidad.
    /// </summary>
    [Fact]
    public async Task Identidad_De256_Da400()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await EditarIdentidadAsync(cliente, new GuardarIdentidadDto(new string('a', 256)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        HttpValidationProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(_ct);
        Assert.Contains("Identidad", problema!.Errors.Keys);
    }

    /// <summary>
    /// Los espacios del principio y del final no se guardan, y el máximo se cuenta sin ellos: una identidad
    /// de 255 con espacios alrededor da 200.
    /// </summary>
    [Fact]
    public async Task Identidad_De255ConEspaciosEnLosExtremos_Da200_YSeGuardaSinEllos()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        string texto = new('a', 255);

        // Con "with", la identidad llega a la API tal cual, con sus espacios.
        GuardarIdentidadDto datos = new GuardarIdentidadDto(null) with { Identidad = $"  {texto}  " };
        HttpResponseMessage respuesta = await EditarIdentidadAsync(cliente, datos);
        IdentidadDto? vista = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(texto, vista!.Identidad);
    }

    /// <summary>
    /// Una identidad solo con espacios da 200, y se guarda como vacía (null).
    /// </summary>
    [Fact]
    public async Task Identidad_SoloEspacios_Da200_YQuedaNull()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await EditarIdentidadAsync(cliente, new GuardarIdentidadDto("   "));
        IdentidadDto? vista = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Null(vista!.Identidad);
    }

    /// <summary>
    /// La identidad de un usuario no la ve otro: la del otro sigue en null.
    /// </summary>
    [Fact]
    public async Task Identidad_DeUnUsuario_NoLaVeOtro()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();
        (await EditarIdentidadAsync(ana, new GuardarIdentidadDto("Soy una persona que lee cada día"))).EnsureSuccessStatusCode();

        IdentidadDto? deLuis = await luis.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        Assert.Null(deLuis!.Identidad);
    }

    /// <summary>
    /// Cambiar la identidad con una versión que ya no es la del servidor da 412, y no se guarda: otro móvil la
    /// cambió antes.
    /// </summary>
    [Fact]
    public async Task Identidad_ConLaVersionVieja_Da412_YNoCambia()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        IdentidadDto? antes = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        (await cliente.EnviarConVersionAsync(HttpMethod.Put, "/api/identidad", new GuardarIdentidadDto("Soy lector"), antes!.Version)).EnsureSuccessStatusCode();
        HttpResponseMessage respuesta = await cliente.EnviarConVersionAsync(HttpMethod.Put, "/api/identidad", new GuardarIdentidadDto("Soy corredor"), antes.Version);
        IdentidadDto? vista = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        Assert.Equal(HttpStatusCode.PreconditionFailed, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.VersionDistinta, problema?.Type);
        Assert.Equal("Soy lector", vista!.Identidad);
    }

    /// <summary>
    /// Cambiar la identidad sin la cabecera If-Match da 428.
    /// </summary>
    [Fact]
    public async Task Identidad_SinIfMatch_Da428()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PutAsJsonAsync("/api/identidad", new GuardarIdentidadDto("Soy lector"), _ct);

        Assert.Equal(HttpStatusCode.PreconditionRequired, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.FaltaVersion, problema?.Type);
    }

    /// <summary>
    /// Editar las preferencias da 204, y al pedirlas salen iguales.
    /// </summary>
    [Fact]
    public async Task Preferencias_Editar_Da204_YSalenIguales()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        PreferenciaDto preferencias = new(true, ReglaRacha.Todos, "Europe/Madrid");

        HttpResponseMessage respuesta = await cliente.PutAsJsonAsync("/api/preferencias", preferencias, _ct);
        PreferenciaDto? vistas = await cliente.GetFromJsonAsync<PreferenciaDto>("/api/preferencias", _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(preferencias, vistas);
    }

    /// <summary>
    /// Los espacios del principio y del final de la zona no se guardan.
    /// </summary>
    [Fact]
    public async Task Preferencias_ZonaConEspacios_Da204_YSeGuardaSinEllos()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        PreferenciaDto preferencias = new(true, ReglaRacha.Todos, "Europe/Madrid");

        // Con "with", la zona llega a la API tal cual, con sus espacios.
        HttpResponseMessage respuesta = await cliente.PutAsJsonAsync("/api/preferencias", preferencias with { ZonaHoraria = "  Europe/Madrid  " }, _ct);
        PreferenciaDto? vistas = await cliente.GetFromJsonAsync<PreferenciaDto>("/api/preferencias", _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(preferencias, vistas);
    }

    /// <summary>
    /// Preferencias que la API no tiene que aceptar, cada una con el campo que tiene que fallar.
    /// </summary>
    public static TheoryData<PreferenciaDto, string> PreferenciasNoValidas =>
    [
        (new PreferenciaDto(false, (ReglaRacha)99, "Europe/Madrid"), "TipoRacha"),
        (new PreferenciaDto(false, ReglaRacha.AlMenosUno, "Marte/Olimpo"), "ZonaHoraria"),
        (new PreferenciaDto(false, ReglaRacha.AlMenosUno, new string('a', 41)), "ZonaHoraria"),
    ];

    /// <summary>
    /// Guardar preferencias no válidas da 400, y la respuesta dice qué campo es el que falla.
    /// </summary>
    [Theory]
    [MemberData(nameof(PreferenciasNoValidas))]
    public async Task Preferencias_NoValidas_DiceQueCampoFalla(PreferenciaDto datos, string campo)
    {
        HttpClient cliente = await api.ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PutAsJsonAsync("/api/preferencias", datos, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        HttpValidationProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(_ct);
        Assert.Contains(campo, problema!.Errors.Keys);
    }

    /// <summary>
    /// Sin token, pedir las preferencias da 401.
    /// </summary>
    [Fact]
    public async Task Preferencias_SinSesion_Da401()
    {
        HttpClient cliente = api.CreateClient();

        HttpResponseMessage respuesta = await cliente.GetAsync("/api/preferencias", _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    /// <summary>
    /// Cambia la identidad que nadie más ha tocado: pide su versión y la cambia con ella. Devuelve la respuesta.
    /// </summary>
    private async Task<HttpResponseMessage> EditarIdentidadAsync(HttpClient cliente, GuardarIdentidadDto datos)
    {
        IdentidadDto? identidad = await cliente.GetFromJsonAsync<IdentidadDto>("/api/identidad", _ct);

        return await cliente.EnviarConVersionAsync(HttpMethod.Put, "/api/identidad", datos, identidad!.Version);
    }
}
