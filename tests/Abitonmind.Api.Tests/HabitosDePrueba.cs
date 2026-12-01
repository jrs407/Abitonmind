using System.Net.Http.Json;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Contratos;

namespace Abitonmind.Api.Tests;


public static class HabitosDePrueba
{
    /// <summary>
    /// Un hábito válido: todos los días, sin hora y sin anterior. Cada test cambia solo lo que le interesa, con "with".
    /// </summary>
    /// <param name="nombre">El nombre del hábito.</param>
    /// <returns>Los datos para crearlo o editarlo.</returns>
    public static GuardarHabitoDto HabitoValido(string nombre)
    {
        return new GuardarHabitoDto(Guid.NewGuid(), nombre, null, null, null, DiasSemana.Todos, null, null, null, false);
    }

    /// <summary>
    /// Crea un hábito y devuelve su id. Si la API no lo crea, el test falla aquí.
    /// </summary>
    /// <param name="cliente">El cliente con la sesión del usuario.</param>
    /// <param name="datos">Los datos del hábito.</param>
    /// <returns>El id del hábito creado.</returns>
    public static async Task<Guid> CrearHabitoAsync(this HttpClient cliente, GuardarHabitoDto datos)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;

        HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("/api/habitos", datos, ct);
        respuesta.EnsureSuccessStatusCode();

        HabitoDto? habito = await respuesta.Content.ReadFromJsonAsync<HabitoDto>(ct);

        return habito!.Id;
    }

    /// <summary>
    /// Pide un hábito. Si la API no lo devuelve, el test falla aquí.
    /// </summary>
    /// <param name="cliente">El cliente con la sesión del usuario.</param>
    /// <param name="id">El id del hábito.</param>
    /// <returns>El hábito, como lo devuelve la API.</returns>
    public static async Task<HabitoDto> VerHabitoAsync(this HttpClient cliente, Guid id)
    {
        HabitoDto? habito = await cliente.GetFromJsonAsync<HabitoDto>($"/api/habitos/{id}", TestContext.Current.CancellationToken);

        return habito!;
    }

    /// <summary>
    /// Edita un hábito que nadie más ha tocado: pide su versión y lo edita con ella.
    /// </summary>
    /// <param name="cliente">El cliente con la sesión del usuario.</param>
    /// <param name="id">El id del hábito.</param>
    /// <param name="datos">Los datos nuevos del hábito.</param>
    /// <returns>La respuesta de la API, para que cada test mire lo que le interese.</returns>
    public static async Task<HttpResponseMessage> EditarHabitoAsync(this HttpClient cliente, Guid id, GuardarHabitoDto datos)
    {
        HabitoDto habito = await cliente.VerHabitoAsync(id);

        return await cliente.EnviarConVersionAsync(HttpMethod.Put, $"/api/habitos/{id}", datos, habito.Version);
    }
}
