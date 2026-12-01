using Abitonmind.Data;
using Microsoft.EntityFrameworkCore;

namespace Abitonmind.Api.Servicios;

/// <summary>
/// Clase para ir actualizando y sincronizando las versiones con el core.
/// </summary>
/// <param name="db"></param>
public class Versiones(AbitonmindContext db)
{
    /// <summary>
    /// Actualiza la última version de un usuario.
    /// </summary>
    /// <param name="usuarioId"></param>
    /// <returns></returns>
    public async Task<long> SiguienteVersionAsync(string usuarioId)
    {
        await db.Users.Where(u => u.Id == usuarioId).ExecuteUpdateAsync(version => version.SetProperty(u => u.UltimaVersion, u => u.UltimaVersion + 1));

        return await db.Users.Where(u => u.Id == usuarioId).Select(u => u.UltimaVersion).SingleAsync(); ;
    }

    /// <summary>
    /// Devuelve la versión entre comillas
    /// </summary>
    /// <param name="version"></param>
    /// <returns></returns>
    public static string Etiqueta(long version)
    {
        return $"\"{version}\"";
    }
}