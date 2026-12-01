using System.Net.Http.Headers;
using System.Net.Http.Json;
using Abitonmind.Api.Servicios;

namespace Abitonmind.Api.Tests;

/// <summary>
/// Peticiones que mandan la versión que tiene el móvil, para que la API solo cambie algo si nadie lo ha cambiado antes.
/// </summary>
public static class ConVersion
{
    /// <summary>
    /// Envía los datos con la versión en la cabecera If-Match.
    /// </summary>
    /// <typeparam name="T">El tipo de los datos.</typeparam>
    /// <param name="cliente">El cliente con la sesión del usuario.</param>
    /// <param name="metodo">El método HTTP (PUT, PATCH...).</param>
    /// <param name="ruta">La ruta de lo que se cambia.</param>
    /// <param name="datos">Los datos nuevos.</param>
    /// <param name="version">La versión que tiene el móvil.</param>
    /// <returns>La respuesta de la API.</returns>
    public static Task<HttpResponseMessage> EnviarConVersionAsync<T>(this HttpClient cliente, HttpMethod metodo, string ruta, T datos, long version)
    {
        var peticion = new HttpRequestMessage(metodo, ruta)
        {
            Content = JsonContent.Create(datos)
        };

        peticion.Headers.IfMatch.Add(new EntityTagHeaderValue(Versiones.Etiqueta(version)));

        return cliente.SendAsync(peticion, TestContext.Current.CancellationToken);
    }
}
