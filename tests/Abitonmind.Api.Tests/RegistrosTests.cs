using System.Net;
using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;
using Microsoft.AspNetCore.Mvc;
using static Abitonmind.Api.Tests.HabitosDePrueba;

namespace Abitonmind.Api.Tests;

public class RegistrosTests(AbitonmindFactory api) : IClassFixture<AbitonmindFactory>
{
    private const string Madrid = "Europe/Madrid";

    // UTC+14: el primer sitio del mundo en empezar el día.
    private const string Kiritimati = "Pacific/Kiritimati";

    // Jueves 26 de noviembre de 2026, a las 12:00 en UTC (13:00 en Madrid).
    private static readonly DateTimeOffset JuevesAMediodia = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    // Domingo 29 de noviembre de 2026, a las 09:59 en UTC (23:59 del domingo en Kiritimati).
    private static readonly DateTimeOffset UltimoMinutoDelDomingoEnKiritimati = new(2026, 11, 29, 9, 59, 0, TimeSpan.Zero);

    // Domingo 29 de noviembre de 2026, a las 10:00 en UTC (00:00 del lunes en Kiritimati).
    private static readonly DateTimeOffset PrimerMinutoDelLunesEnKiritimati = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    /// <summary>
    /// El jueves, marcar el jueves da 204, y marcar otra vez lo mismo, también.
    /// </summary>
    [Fact]
    public async Task Marcar_Hoy_DosVeces_Da204Y204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);
        string ruta = RutaDelRegistro(id, "2026-11-26");

        HttpResponseMessage primera = await cliente.PutAsync(ruta, null, _ct);
        HttpResponseMessage segunda = await cliente.PutAsync(ruta, null, _ct);

        Assert.Equal(HttpStatusCode.NoContent, primera.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, segunda.StatusCode);
    }

    /// <summary>
    /// Un día pasado se puede marcar: el jueves, marcar el miércoles (ayer) da 204.
    /// </summary>
    [Fact]
    public async Task Marcar_Ayer_Da204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-25"), null, _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }

    /// <summary>
    /// Un día futuro no se puede marcar: el jueves, marcar el viernes (mañana) da 400.
    /// </summary>
    [Fact]
    public async Task Marcar_Manana_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-27"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.DiaFuturo, problema?.Type);
    }

    /// <summary>
    /// Un hábito sin días no toca nunca, así que no se puede marcar.
    /// </summary>
    [Fact]
    public async Task Marcar_HoyUnoSinDias_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Ninguno);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-26"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.NoTocaEseDia, problema?.Type);
    }

    /// <summary>
    /// El jueves, un hábito de todos los días menos el jueves no se puede marcar.
    /// </summary>
    [Fact]
    public async Task Marcar_HoyUnoQueNoToca_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos & ~DiasSemana.Jueves);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-26"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.NoTocaEseDia, problema?.Type);
    }

    /// <summary>
    /// Se mira si toca el día que se marca, no hoy: el jueves, un hábito de todos los días menos el miércoles no se puede marcar el miércoles.
    /// </summary>
    [Fact]
    public async Task Marcar_AyerUnoQueAyerNoTocaba_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos & ~DiasSemana.Miercoles);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-25"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.NoTocaEseDia, problema?.Type);
    }

    /// <summary>
    /// A las 23:59 del domingo en Kiritimati, todavía es domingo allí: un hábito de los domingos se marca.
    /// </summary>
    [Fact]
    public async Task Marcar_UltimoMinutoDelDomingoEnSuZona_Da204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(UltimoMinutoDelDomingoEnKiritimati, Kiritimati, DiasSemana.Domingo);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-29"), null, _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }

    /// <summary>
    /// Un minuto después ya es lunes en Kiritimati, aunque en UTC siga siendo domingo: allí el domingo ya es ayer, y se marca.
    /// </summary>
    [Fact]
    public async Task Marcar_DomingoCuandoEnSuZonaYaEsLunes_Da204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(PrimerMinutoDelLunesEnKiritimati, Kiritimati, DiasSemana.Domingo);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-29"), null, _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }

    /// <summary>
    /// A las 23:59 del domingo en Kiritimati, allí el lunes aún no ha llegado: marcar el lunes da 400.
    /// </summary>
    [Fact]
    public async Task Marcar_LunesCuandoEnSuZonaAunEsDomingo_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(UltimoMinutoDelDomingoEnKiritimati, Kiritimati, DiasSemana.Todos);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-30"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.DiaFuturo, problema?.Type);
    }

    /// <summary>
    /// En Kiritimati ya es lunes, pero un hábito de los domingos no toca el lunes.
    /// </summary>
    [Fact]
    public async Task Marcar_LunesEnSuZonaUnoDeLosDomingos_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(PrimerMinutoDelLunesEnKiritimati, Kiritimati, DiasSemana.Domingo);

        HttpResponseMessage respuesta = await cliente.PutAsync(RutaDelRegistro(id, "2026-11-30"), null, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.NoTocaEseDia, problema?.Type);
    }

    /// <summary>
    /// Desmarcar hoy uno marcado da 204. Otra vez, ya sin marcar, también 204.
    /// </summary>
    [Fact]
    public async Task Desmarcar_Hoy_DosVeces_Da204Y204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);
        string ruta = RutaDelRegistro(id, "2026-11-26");
        (await cliente.PutAsync(ruta, null, _ct)).EnsureSuccessStatusCode();

        HttpResponseMessage primera = await cliente.DeleteAsync(ruta, _ct);
        HttpResponseMessage segunda = await cliente.DeleteAsync(ruta, _ct);

        Assert.Equal(HttpStatusCode.NoContent, primera.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, segunda.StatusCode);
    }

    /// <summary>
    /// El jueves, marcar, desmarcar y volver a marcar el jueves da 204 las tres veces: la marca desmarcada se vuelve a marcar, no se crea otra.
    /// </summary>
    [Fact]
    public async Task MarcarDesmarcarYVolverAMarcar_Da204LasTresVeces()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);
        string ruta = RutaDelRegistro(id, "2026-11-26");

        HttpResponseMessage marcar = await cliente.PutAsync(ruta, null, _ct);
        HttpResponseMessage desmarcar = await cliente.DeleteAsync(ruta, _ct);
        HttpResponseMessage volverAMarcar = await cliente.PutAsync(ruta, null, _ct);

        Assert.Equal(HttpStatusCode.NoContent, marcar.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, desmarcar.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, volverAMarcar.StatusCode);
    }

    /// <summary>
    /// Un día pasado se puede desmarcar: el jueves, desmarcar el miércoles (ayer), que estaba marcado, da 204.
    /// </summary>
    [Fact]
    public async Task Desmarcar_Ayer_Da204()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);
        string ruta = RutaDelRegistro(id, "2026-11-25");
        (await cliente.PutAsync(ruta, null, _ct)).EnsureSuccessStatusCode();

        HttpResponseMessage respuesta = await cliente.DeleteAsync(ruta, _ct);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }

    /// <summary>
    /// Un día futuro no se puede desmarcar: el jueves, desmarcar el viernes (mañana) da 400.
    /// </summary>
    [Fact]
    public async Task Desmarcar_Manana_Da400()
    {
        var (cliente, id) = await UsuarioConHabitoAsync(JuevesAMediodia, Madrid, DiasSemana.Todos);

        HttpResponseMessage respuesta = await cliente.DeleteAsync(RutaDelRegistro(id, "2026-11-27"), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        ProblemDetails? problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(_ct);
        Assert.Equal(TiposDeError.DiaFuturo, problema?.Type);
    }

    /// <summary>
    /// Un usuario nuevo con su zona horaria y un hábito suyo, en una API con el reloj parado en el momento indicado.
    /// </summary>
    /// <param name="momento">La hora de la API, en UTC.</param>
    /// <param name="zona">La zona horaria del usuario.</param>
    /// <param name="dias">Los días en los que toca el hábito.</param>
    /// <returns>El cliente con la sesión del usuario y el id del hábito.</returns>
    private async Task<(HttpClient Cliente, Guid Id)> UsuarioConHabitoAsync(DateTimeOffset momento, string zona, DiasSemana dias)
    {
        HttpClient cliente = await api.ConReloj(momento).ClienteNuevoAsync();

        HttpResponseMessage respuesta = await cliente.PutAsJsonAsync("/api/preferencias", new PreferenciaDto(false, ReglaRacha.AlMenosUno, zona), _ct);
        respuesta.EnsureSuccessStatusCode();

        Guid id = await cliente.CrearHabitoAsync(HabitoValido("Leer") with { Dias = dias });

        return (cliente, id);
    }

    /// <summary>
    /// La ruta para marcar o desmarcar un hábito en una fecha, escrita como año-mes-día (2026-11-26).
    /// </summary>
    private static string RutaDelRegistro(Guid id, string fecha)
    {
        return $"/api/habitos/{id}/registros/{fecha}";
    }
}
