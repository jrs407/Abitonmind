using System.Net;
using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;
using static Abitonmind.Api.Tests.HabitosDePrueba;

namespace Abitonmind.Api.Tests;

public class VersionesTests(AbitonmindFactory api) : IClassFixture<AbitonmindFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    /// <summary>
    /// El primer cambio de un usuario tiene la versión 1, y cada usuario lleva su propia cuenta.
    /// </summary>
    [Fact]
    public async Task ElPrimerCambio_TieneLaVersion1_YCadaUsuarioLaSuya()
    {
        HttpClient ana = await api.ClienteNuevoAsync();
        HttpClient luis = await api.ClienteNuevoAsync();

        HabitoDto leer = await ana.VerHabitoAsync(await ana.CrearHabitoAsync(HabitoValido("Leer")));
        HabitoDto correr = await luis.VerHabitoAsync(await luis.CrearHabitoAsync(HabitoValido("Correr")));

        Assert.Equal(1, leer.Version);
        Assert.Equal(1, correr.Version);
    }

    /// <summary>
    /// La cuenta es una para todo lo del usuario: un paso creado después de un hábito tiene la versión siguiente.
    /// </summary>
    [Fact]
    public async Task UnPasoDespuesDeUnHabito_TieneLaVersionSiguiente()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        HabitoDto leer = await cliente.VerHabitoAsync(await cliente.CrearHabitoAsync(HabitoValido("Leer")));

        PasoMinimoDto meditar = await CrearMeditarAsync(cliente);

        Assert.Equal(leer.Version + 1, meditar.Version);
    }

    /// <summary>
    /// Editar un hábito le sube la versión.
    /// </summary>
    [Fact]
    public async Task Editar_SubeLaVersion()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarHabitoDto leer = HabitoValido("Leer");
        HabitoDto antes = await cliente.VerHabitoAsync(await cliente.CrearHabitoAsync(leer));

        await cliente.PutAsJsonAsync($"/api/habitos/{leer.Id}", leer with { Nombre = "Leer 20 páginas" }, _ct);
        HabitoDto despues = await cliente.VerHabitoAsync(leer.Id);

        Assert.True(despues.Version > antes.Version);
    }

    /// <summary>
    /// Al quitar días a un hábito, los encadenados que cambian cogen la misma versión que él.
    /// Despertar (L-V) → Estirar (L, X).
    /// </summary>
    [Fact]
    public async Task EditarElAnterior_LosEncadenadosQueCambianCogenSuVersion()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        GuardarHabitoDto despertar = HabitoValido("Despertar") with { Dias = DiasSemana.Lunes | DiasSemana.Martes | DiasSemana.Miercoles | DiasSemana.Jueves | DiasSemana.Viernes };
        Guid despertarId = await cliente.CrearHabitoAsync(despertar);
        Guid estirarId = await cliente.CrearHabitoAsync(HabitoValido("Estirar") with { Dias = DiasSemana.Lunes | DiasSemana.Miercoles, HabitoAntecesorId = despertarId });

        await cliente.PutAsJsonAsync($"/api/habitos/{despertarId}", despertar with { Dias = DiasSemana.Lunes }, _ct);
        HabitoDto despertarEditado = await cliente.VerHabitoAsync(despertarId);
        HabitoDto estirarRecortado = await cliente.VerHabitoAsync(estirarId);

        Assert.Equal(despertarEditado.Version, estirarRecortado.Version);
    }

    /// <summary>
    /// Un cambio que la API rechaza no gasta número: el siguiente cambio coge el que tocaba.
    /// </summary>
    [Fact]
    public async Task UnCambioRechazado_NoGastaVersion()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        HabitoDto leer = await cliente.VerHabitoAsync(await cliente.CrearHabitoAsync(HabitoValido("Leer")));

        HttpResponseMessage rechazado = await cliente.PostAsJsonAsync("/api/habitos", HabitoValido("Desayunar") with { HabitoAntecesorId = Guid.NewGuid() }, _ct);
        HabitoDto correr = await cliente.VerHabitoAsync(await cliente.CrearHabitoAsync(HabitoValido("Correr")));

        Assert.Equal(HttpStatusCode.BadRequest, rechazado.StatusCode);
        Assert.Equal(leer.Version + 1, correr.Version);
    }

    /// <summary>
    /// Pulsar + cambia la versión de las repeticiones, y deja la del paso como estaba.
    /// </summary>
    [Fact]
    public async Task Sumar_CambiaLaVersionDeLasRepeticiones_YNoLaDelPaso()
    {
        HttpClient cliente = await api.ClienteNuevoAsync();
        PasoMinimoDto antes = await CrearMeditarAsync(cliente);

        HttpResponseMessage respuesta = await cliente.PostAsync($"/api/pasosminimos/{antes.Id}/sumar", null, _ct);
        PasoMinimoDto? despues = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        Assert.Equal(antes.Version, despues!.Version);
        Assert.True(despues.VersionRepeticion > antes.Version);
    }

    /// <summary>
    /// Crea el paso Meditar y devuelve lo que responde la API. Si no lo crea, el test falla aquí.
    /// </summary>
    private async Task<PasoMinimoDto> CrearMeditarAsync(HttpClient cliente)
    {
        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/pasosminimos", new GuardarPasoMinimoDto(Guid.NewGuid(), "Meditar", null, null, null), _ct);
        respuesta.EnsureSuccessStatusCode();

        PasoMinimoDto? paso = await respuesta.Content.ReadFromJsonAsync<PasoMinimoDto>(_ct);

        return paso!;
    }
}
