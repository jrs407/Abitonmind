using System.Security.Claims;
using Abitonmind.Core.Entidades;
using Abitonmind.Core.Contratos;
using Abitonmind.Data;
using Abitonmind.Api.Servicios;
using Abitonmind.Api.Seguridad;
using Abitonmind.Api.Errores;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Abitonmind.Api.Filtros;
using Microsoft.AspNetCore.Mvc;


namespace Abitonmind.Api.Endpoints;

/// <summary>
/// Clase que lista los endpoints de pasos minimos.
/// </summary>
public static class PasosMinimosEndpoints
{
    /// <summary>
    /// Expresión para transformar un listado en dto, para simplificar consultas
    /// </summary>
    private static readonly Expression<Func<PasoMinimo, PasoMinimoDto>> ComoDto = pm => new PasoMinimoDto(pm.Id, pm.Nombre, pm.Descripcion, pm.Preparacion, pm.Repeticion, pm.ColorPasoMinimo, pm.Version, pm.VersionRepeticion);

    /// <summary>
    /// Versión compilada de ComoDto para convertir entidades ya cargadas en memoria.
    /// </summary>
    private static readonly Func<PasoMinimo, PasoMinimoDto> ComoDtoEnMemoria = ComoDto.Compile();

    /// <summary>
    /// Busca un paso mínimo por su id, pero solo si es del usuario indicado y no está archivado. Si no se cumple alguna de las tres cosas, devuelve null.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuarioId"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<PasoMinimo?> BuscarPasoMinimoAsync(Guid id, string usuarioId, AbitonmindContext db)
    {
        return await db.ActivosDe(usuarioId).FirstOrDefaultAsync(pm => pm.Id == id);
    }

    /// <summary>
    /// Obtiene los pasos mínimos de un usuario que no están archivados.
    /// </summary>
    /// <param name="db"></param>
    /// <param name="usuarioId"></param>
    /// <returns></returns>
    private static IQueryable<PasoMinimo> ActivosDe(this AbitonmindContext db, string usuarioId)
    {
        return db.PasosMinimos.Where(pm => pm.UsuarioId == usuarioId && pm.FechaArchivado == null);
    }

    /// <summary>
    /// Creación del mapa de endpoints de pasos minimos.
    /// </summary>
    /// <param name="app"></param>
    public static void MapPasosMinimos(this WebApplication app)
    {
        // Ruta base del endpoint
        var grupo = app.MapGroup("/api/pasosminimos").RequireAuthorization();

        // Endpoint que devuelve todos los pasos minimos del usuario que hace la petición (sin los archivados).
        grupo.MapGet("/", ListarAsync);

        // Endpoint que dado un id, devuelve un Paso minimo.
        grupo.MapGet("/{id:guid}", VerAsync);

        // Endpoint que crea un paso minimo.
        grupo.MapPost("/", CrearAsync).AddEndpointFilter<ReintentarSiLaClaveYaExiste>();

        // Endpoint que edita un paso minimo
        grupo.MapPut("/{id:guid}", EditarAsync);

        // Endpoint de eliminacion de un paso minimo, usa borrado logico
        grupo.MapDelete("/{id:guid}", EliminarAsync);

        // Suma uno a las repeticiones de un paso minimo.
        grupo.MapPost("/{id:guid}/sumar", SumarAsync);

        // Resta uno a las repeticiones de un paso minimo.
        grupo.MapPost("/{id:guid}/restar", RestarAsync);
    }

    /// <summary>
    /// Método que obtiene una lista de pasos mínimos dado un usuario.
    /// </summary>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Ok<List<PasoMinimoDto>>> ListarAsync(ClaimsPrincipal usuario, AbitonmindContext db)
    {
        string usuarioId = usuario.IdDelUsuario();

        List<PasoMinimoDto> pasosMinimos = await db.ActivosDe(usuarioId)
                                                .Select(ComoDto)
                                                .ToListAsync();

        return TypedResults.Ok(pasosMinimos);
    }

    /// <summary>
    /// Método que sirve para obtener un paso minimo concreto.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns> 
    private static async Task<Results<Ok<PasoMinimoDto>, NotFound>> VerAsync(Guid id, ClaimsPrincipal usuario, AbitonmindContext db)
    {
        PasoMinimoDto? pasoMinimo = await db.ActivosDe(usuario.IdDelUsuario())
                            .Where(pm => pm.Id == id)
                            .Select(ComoDto)
                            .FirstOrDefaultAsync();

        if (pasoMinimo is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(pasoMinimo);
    }

    /// <summary>
    /// Método que crea un paso mínimo
    /// </summary>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<Created<PasoMinimoDto>, Ok<PasoMinimoDto>, ProblemHttpResult>> CrearAsync(GuardarPasoMinimoDto datos, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        PasoMinimo? existente = await db.PasosMinimos.FindAsync(datos.Id);

        if (existente is not null)
        {
            if (existente.UsuarioId != usuarioId)
            {
                return Problemas.Conflicto(TiposDeError.IdOcupado, "Ya existe un paso mínimo con ese id.");
            }

            return TypedResults.Ok(ComoDtoEnMemoria(existente));
        }

        PasoMinimo pasoMinimo = new PasoMinimo { Id = datos.Id, UsuarioId = usuarioId, Nombre = datos.Nombre, Descripcion = datos.Descripcion, Preparacion = datos.Preparacion, ColorPasoMinimo = datos.ColorPasoMinimo, Version = version };

        db.PasosMinimos.Add(pasoMinimo);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.Created($"/api/pasosminimos/{pasoMinimo.Id}", ComoDtoEnMemoria(pasoMinimo));
    }

    /// <summary>
    /// Método que edita un paso mínimo.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <param name="siVersion"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<PasoMinimoDto>, NotFound, ProblemHttpResult>> EditarAsync(Guid id, GuardarPasoMinimoDto datos, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones, [FromHeader(Name = "If-Match")] string? siVersion)
    {
        if(datos.Id != id)
        {
            return Problemas.Regla(TiposDeError.IdDistinto, "El id de la ruta y el del cuerpo no coinciden.");
        }

        if (siVersion is null)
        {
            return Problemas.FaltaPrecondicion(TiposDeError.FaltaVersion, "Falta la cabecera If-Match con la versión.");
        }

        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var pasoMinimo = await BuscarPasoMinimoAsync(id, usuarioId, db);

        if (pasoMinimo is null)
        {
            return TypedResults.NotFound();
        }

        if (siVersion != Versiones.Etiqueta(pasoMinimo.Version))
        {
            return Problemas.Precondicion(TiposDeError.VersionDistinta, "Este paso minimo ya se cambió en otro sitio, el cambio no se guardó.");
        }

        pasoMinimo.Nombre = datos.Nombre;
        pasoMinimo.Descripcion = datos.Descripcion;
        pasoMinimo.Preparacion = datos.Preparacion;
        pasoMinimo.ColorPasoMinimo = datos.ColorPasoMinimo;
        pasoMinimo.Version = version;

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        
        return TypedResults.Ok(ComoDtoEnMemoria(pasoMinimo));
    }

    /// <summary>
    /// Método que elimina un paso mínimo.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="hoyDelUsuario"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<NoContent, NotFound>> EliminarAsync(Guid id, ClaimsPrincipal usuario, AbitonmindContext db, HoyDelUsuario hoyDelUsuario, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var pasoMinimo = await BuscarPasoMinimoAsync(id, usuarioId, db);

        if (pasoMinimo is null)
        {
            return TypedResults.NotFound();
        }

        DateOnly hoy = await hoyDelUsuario.CalcularAsync(usuarioId);

        pasoMinimo.FechaArchivado = hoy;
        pasoMinimo.Version = version;

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.NoContent();
    }

    /// <summary>
    /// Método que suma 1 a las repeticiones.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<PasoMinimoDto>, NotFound>> SumarAsync(Guid id, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var pasoMinimo = await BuscarPasoMinimoAsync(id, usuarioId, db);

        if (pasoMinimo is null)
        {
            return TypedResults.NotFound();
        }

        pasoMinimo.Repeticion++;
        pasoMinimo.VersionRepeticion = version;

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.Ok(ComoDtoEnMemoria(pasoMinimo));
    }

    /// <summary>
    /// Método que resta 1 a repeticiones
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<PasoMinimoDto>, NotFound>> RestarAsync(Guid id, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var pasoMinimo = await BuscarPasoMinimoAsync(id, usuarioId, db);

        if (pasoMinimo is null)
        {
            return TypedResults.NotFound();
        }

        if (pasoMinimo.Repeticion >= 1)
        {
            pasoMinimo.Repeticion--;
            pasoMinimo.VersionRepeticion = version;

            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }

        return TypedResults.Ok(ComoDtoEnMemoria(pasoMinimo));
    }
}