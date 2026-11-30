using Abitonmind.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Abitonmind.Api.Filtros;

/// <summary>
/// Si al guardar la clave ya existe, por que otra petición la guardó a la vez, lo vuelve a intentar una vez más.
/// </summary>
public class ReintentarSiLaClaveYaExiste : IEndpointFilter
{
    /// <summary>
    /// Método que ejecuta de nuevo el endpoint si al intentar guardar, la clave ya existia.
    /// </summary>
    /// <param name="contexto"></param>
    /// <param name="siguiente"></param>
    /// <returns></returns>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate siguiente)
    {
        try
        {
            return await siguiente(contexto);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            contexto.HttpContext.RequestServices.GetRequiredService<AbitonmindContext>().ChangeTracker.Clear();

            return await siguiente(contexto);
        }
    }
}