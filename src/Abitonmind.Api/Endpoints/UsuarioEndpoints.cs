using System.Security.Claims;
using Abitonmind.Core.Contratos;
using Abitonmind.Data;
using Abitonmind.Api.Seguridad;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Abitonmind.Api.Errores;
using Abitonmind.Api.Servicios;
using Abitonmind.Data.Entidades;

namespace Abitonmind.Api.Endpoints;

/// <summary>
/// Clase que lista los endpoints relacionados con los usuarios.
/// </summary>
public static class UsuarioEndpoints
{
    /// <summary>
    /// Creación del mapa de endpoints de usuarios.
    /// </summary>
    /// <param name="app"></param>
    public static void MapUsuarios(this WebApplication app)
    {
        // Ruta base del endpoint.
        var grupo = app.MapGroup("/api").RequireAuthorization();

        // Sirve para obtener el rol del usuario.
        grupo.MapGet("/yo", Yo);

        // Devuelve la identidad de un usuario.
        grupo.MapGet("/identidad", VerIdentidadAsync);

        // Crea una identidad para un usuario.
        grupo.MapPut("/identidad", EditarIdentidadAsync);

        // Obtiene las preferencias de un usuario.
        grupo.MapGet("/preferencias", VerPreferenciasAsync);

        // Endpoint que edita las preferencias
        grupo.MapPut("/preferencias", EditarPreferenciasAsync);
    }

    /// <summary>
    /// Método estático que dice si un usuario es admin.
    /// </summary>
    /// <param name="usuario"></param>
    /// <returns></returns>
    private static Ok<YoDto> Yo(ClaimsPrincipal usuario)
    {
        return TypedResults.Ok(new YoDto(usuario.IsInRole(Roles.Admin)));
    }

    /// <summary>
    /// Método que devuelve la identidad del usuario.
    /// </summary>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<IdentidadDto>, NotFound>> VerIdentidadAsync(ClaimsPrincipal usuario, AbitonmindContext db)
    {
        string usuarioId = usuario.IdDelUsuario();

        IdentidadDto? identidad = await db.Users
            .Where(u => u.Id == usuarioId)
            .Select(u => new IdentidadDto(u.Identidad, u.VersionIdentidad))
            .FirstOrDefaultAsync();

        if (identidad is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(identidad);
    }

    /// <summary>
    ///  Método que edita la identidad del usuario.
    /// </summary>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <param name="siVersion"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<IdentidadDto>, NotFound, ProblemHttpResult>> EditarIdentidadAsync(GuardarIdentidadDto datos, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones, [FromHeader(Name = "If-Match")] string? siVersion)
    {
        if (siVersion is null)
        {
            return Problemas.FaltaPrecondicion(TiposDeError.FaltaVersion, "Falta la cabecera If-Match con la versión.");
        }

        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var cuenta = await db.Users.FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (cuenta is null)
        {
            return TypedResults.NotFound();
        }

        if (siVersion != Versiones.Etiqueta(cuenta.VersionIdentidad))
        {
            return Problemas.Precondicion(TiposDeError.VersionDistinta, "La identidad ya se cambió en otro sitio: el cambio no se guardó.");
        }

        cuenta.Identidad = datos.Identidad;
        cuenta.VersionIdentidad = version;
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.Ok(new IdentidadDto(cuenta.Identidad, cuenta.VersionIdentidad));
    }

    /// <summary>
    /// Método que devuelve las preferencias del usuario.
    /// </summary>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<PreferenciaDto>, NotFound>> VerPreferenciasAsync(ClaimsPrincipal usuario, AbitonmindContext db)
    {
        string usuarioId = usuario.IdDelUsuario();

        PreferenciaDto? preferencias = await db.Users
            .Where(u => u.Id == usuarioId)
            .Select(u => new PreferenciaDto(u.HabitoPlegado, u.TipoRacha, u.ZonaHoraria))
            .FirstOrDefaultAsync();

        if (preferencias is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(preferencias);
    }

    /// <summary>
    /// Método que edita las preferencias del usuario.
    /// </summary>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Results<NoContent, NotFound>> EditarPreferenciasAsync(PreferenciaDto datos, ClaimsPrincipal usuario, AbitonmindContext db)
    {
        string usuarioId = usuario.IdDelUsuario();

        var cuenta = await db.Users.FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (cuenta is null)
        {
            return TypedResults.NotFound();
        }

        cuenta.HabitoPlegado = datos.HabitoPlegado;
        cuenta.TipoRacha = datos.TipoRacha;
        cuenta.ZonaHoraria = datos.ZonaHoraria;

        await db.SaveChangesAsync();

        return TypedResults.NoContent();
    }
}
