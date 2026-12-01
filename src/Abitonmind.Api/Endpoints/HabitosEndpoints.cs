using System.Security.Claims;
using Abitonmind.Core.Reglas;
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
/// Clase que lista los endpoints de habitos.
/// </summary>
public static class HabitosEndpoints
{
    /// <summary>
    /// Expresión para transformar un listado en dto, para simplificar consultas
    /// </summary>
    private static readonly Expression<Func<Habito, HabitoDto>> ComoDto = h => new HabitoDto(h.Id, h.Nombre, h.Descripcion, h.Preparacion, h.Hora, h.Dias, h.Tipo, h.HabitoAntecesorId, h.ColorHabito, h.Recordatorio, h.Version);

    /// <summary>
    /// Versión compilada de ComoDto para convertir entidades ya cargadas en memoria.
    /// </summary>
    private static readonly Func<Habito, HabitoDto> ComoDtoEnMemoria = ComoDto.Compile();

    /// <summary>
    /// Busca un hábito por su id, pero solo si es del usuario indicado y no está archivado. Si no se cumple alguna de las tres cosas, devuelve null.
    /// </summary>
    private static async Task<Habito?> BuscarHabitoAsync(Guid id, string usuarioId, AbitonmindContext db)
    {
        return await db.ActivosDe(usuarioId).FirstOrDefaultAsync(h => h.Id == id);
    }

    /// <summary>
    /// Obtiene los habitos de un usuario que no están archivados.
    /// </summary>
    /// <param name="db"></param>
    /// <param name="usuarioId"></param>
    /// <returns></returns>
    private static IQueryable<Habito> ActivosDe(this AbitonmindContext db, string usuarioId)
    {
        return db.Habitos.Where(h => h.UsuarioId == usuarioId && h.FechaArchivado == null);
    }

    /// <summary>
    /// Creación del mapa de endpoints de habitos.
    /// </summary>
    /// <param name="app"></param>
    public static void MapHabitos(this WebApplication app)
    {
        // Ruta base del endpoint
        var grupo = app.MapGroup("/api/habitos").RequireAuthorization();

        // Endpoint que devuelve todos los habitos del usuario que hace la petición (sin los archivados).
        grupo.MapGet("/", ListarAsync);

        // Endpoint que dado un id, devuelve un habito.
        grupo.MapGet("/{id:guid}", VerAsync);

        // Endpoint que crea un habito.
        grupo.MapPost("/", CrearAsync).AddEndpointFilter<ReintentarSiLaClaveYaExiste>();

        // Endpoint que edita un habito.
        grupo.MapPut("/{id:guid}", EditarAsync);

        // Endpoint de eliminacion de habito, usa borrado logico
        grupo.MapDelete("/{id:guid}", EliminarAsync);

        // Endpoint que marca un habito como hecho en una fecha.
        grupo.MapPut("/{id:guid}/registros/{fecha:datetime}", MarcarAsync);

        // Endpoint que desmarca un habito en una fecha.
        grupo.MapDelete("/{id:guid}/registros/{fecha:datetime}", DesmarcarAsync);
    }

    /// <summary>
    /// Método que obtiene la lista de habitos de un usuario.
    /// </summary>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Ok<List<HabitoDto>>> ListarAsync(ClaimsPrincipal usuario, AbitonmindContext db)
    {
        string usuarioId = usuario.IdDelUsuario();

        List<HabitoDto> habitos = await db.ActivosDe(usuarioId)
                                        .Select(ComoDto)
                                        .ToListAsync();

        return TypedResults.Ok(habitos);
    }

    /// <summary>
    /// Método que devuelve un habito concreto.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<HabitoDto>, NotFound>> VerAsync(Guid id, ClaimsPrincipal usuario, AbitonmindContext db)
    {
        HabitoDto? habito = await db.ActivosDe(usuario.IdDelUsuario())
                    .Where(h => h.Id == id)
                    .Select(ComoDto)
                    .FirstOrDefaultAsync();

        if (habito is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(habito);
    }

    /// <summary>
    /// Método que crea un hábito concreto.
    /// </summary>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<Created<HabitoDto>, Ok<HabitoDto>, ProblemHttpResult>> CrearAsync(GuardarHabitoDto datos, ClaimsPrincipal usuario, AbitonmindContext db, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        Habito? existente = await db.Habitos.FindAsync(datos.Id);

        if (existente is not null)
        {
            if (existente.UsuarioId != usuarioId)
            {
                return Problemas.Conflicto(TiposDeError.IdOcupado, "Ya existe un hábito con ese id.");
            }

            return TypedResults.Ok(ComoDtoEnMemoria(existente));
        }

        var habito = new Habito { UsuarioId = usuarioId, Id = datos.Id, Nombre = datos.Nombre, Descripcion = datos.Descripcion, Preparacion = datos.Preparacion, Hora = datos.Hora, Dias = datos.Dias, Tipo = datos.Tipo, HabitoAntecesorId = datos.HabitoAntecesorId, ColorHabito = datos.ColorHabito, Recordatorio = datos.Recordatorio, Version = version };

        if (datos.HabitoAntecesorId is not null)
        {
            var antecesor = await BuscarHabitoAsync(datos.HabitoAntecesorId.Value, usuarioId, db);

            if (antecesor is null)
            {
                return Problemas.Regla(TiposDeError.AnteriorNoExiste, "El hábito anterior no existe");
            }

            ErrorDeRegla? error = habito.ErrorAlIrDespuesDe(antecesor);

            if (error is not null)
            {
                return Problemas.Regla(error.Tipo, error.Titulo);
            }
        }

        db.Habitos.Add(habito);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.Created($"/api/habitos/{habito.Id}", ComoDtoEnMemoria(habito));
    }

    
    /// <summary>
    /// Método que edita un hábito concreto
    /// </summary>
    /// <param name="id"></param>
    /// <param name="datos"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="hoyDelUsuario"></param>
    /// <param name="versiones"></param>
    /// <param name="siVersion"></param>
    /// <returns></returns>
    private static async Task<Results<Ok<List<HabitoDto>>, NotFound, ProblemHttpResult>> EditarAsync(Guid id, GuardarHabitoDto datos, ClaimsPrincipal usuario, AbitonmindContext db, HoyDelUsuario hoyDelUsuario, Versiones versiones, [FromHeader(Name = "If-Match")] string? siVersion)
    {
        if (datos.Id != id)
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

        var habito = await BuscarHabitoAsync(id, usuarioId, db);

        if (habito is null)
        {
            return TypedResults.NotFound();
        }

        if (siVersion != Versiones.Etiqueta(habito.Version))
        {
            return Problemas.Precondicion(TiposDeError.VersionDistinta, "Este habito ya se cambió en otro sitio, el cambio no se guardó.");
        }

        habito.Nombre = datos.Nombre;
        habito.ColorHabito = datos.ColorHabito;
        habito.Descripcion = datos.Descripcion;
        habito.Dias = datos.Dias;
        habito.HabitoAntecesorId = datos.HabitoAntecesorId;
        habito.Hora = datos.Hora;
        habito.Preparacion = datos.Preparacion;
        habito.Recordatorio = datos.Recordatorio;
        habito.Tipo = datos.Tipo;

        List<Habito> habitos = await db.Habitos.Where(h => h.UsuarioId == usuarioId).ToListAsync();

        if (datos.HabitoAntecesorId is not null)
        {
            var antecesor = await BuscarHabitoAsync(datos.HabitoAntecesorId.Value, usuarioId, db);

            if (antecesor is null)
            {
                return Problemas.Regla(TiposDeError.AnteriorNoExiste, "El hábito anterior no existe");
            }

            ErrorDeRegla? error = habito.ErrorAlIrDespuesDe(antecesor);

            if (error is not null)
            {
                return Problemas.Regla(error.Tipo, error.Titulo);
            }

            if (Cadena.ProvocaCiclo(habito.Id, datos.HabitoAntecesorId.Value, habitos.ToDictionary(h => h.Id, h => h.HabitoAntecesorId)))
            {
                return Problemas.Regla(TiposDeError.Ciclo, "Esto provocaría un ciclo, un habito sería anterior a si mismo.");
            }
        }

        DateOnly hoy = await hoyDelUsuario.CalcularAsync(usuarioId);

        List<Habito> cambiados = [habito, .. Cadena.RecortarPosteriores(habito, habitos, hoy)];

        foreach (Habito cambiado in cambiados)
        {
            cambiado.Version = version;
        }

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.Ok(cambiados.Select(ComoDtoEnMemoria).ToList());
    }

    /// <summary>
    /// Método que elimina un hábito concreto.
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

        var habito = await BuscarHabitoAsync(id, usuarioId, db);

        if (habito is null)
        {
            return TypedResults.NotFound();
        }

        List<Habito> habitos = await db.Habitos.Where(h => h.UsuarioId == usuarioId).ToListAsync();

        DateOnly hoy = await hoyDelUsuario.CalcularAsync(usuarioId);

        foreach (Habito archivado in Cadena.Archivar(habito, habitos, hoy))
        {
            archivado.Version = version;
        }

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.NoContent();
    }

    /// <summary>
    /// Método que marca como completado un hábito concreto.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="fecha"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="hoyDelUsuario"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> MarcarAsync(Guid id, DateOnly fecha, ClaimsPrincipal usuario, AbitonmindContext db, HoyDelUsuario hoyDelUsuario, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var habito = await BuscarHabitoAsync(id, usuarioId, db);

        if (habito is null)
        {
            return TypedResults.NotFound();
        }

        DateOnly hoy = await hoyDelUsuario.CalcularAsync(usuarioId);

        if (fecha > hoy)
        {
            return Problemas.Regla(TiposDeError.DiaFuturo, "No se puede marcar un día futuro.");
        }

        if (!habito.TocaEl(fecha))
        {
            return Problemas.Regla(TiposDeError.NoTocaEseDia, "Este hábito no toca ese día.");
        }

        RegistroHabito? registro = await db.RegistroHabitos.FindAsync(habito.Id, fecha);

        if (registro is null)
        {
            db.RegistroHabitos.Add(new RegistroHabito { HabitoId = habito.Id, Fecha = fecha, Version = version });
        }
        else
        {
            if (registro.Desmarcado)
            {
                registro.Desmarcado = false;
                registro.Version = version;
            }
            else
            {
                return TypedResults.NoContent();
            }

        }

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.NoContent();
    }

    /// <summary>
    /// Método que desmarca un hábito completado.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="fecha"></param>
    /// <param name="usuario"></param>
    /// <param name="db"></param>
    /// <param name="hoyDelUsuario"></param>
    /// <param name="versiones"></param>
    /// <returns></returns>
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> DesmarcarAsync(Guid id, DateOnly fecha, ClaimsPrincipal usuario, AbitonmindContext db, HoyDelUsuario hoyDelUsuario, Versiones versiones)
    {
        string usuarioId = usuario.IdDelUsuario();

        await using var transaccion = await db.Database.BeginTransactionAsync();
        long version = await versiones.SiguienteVersionAsync(usuarioId);

        var habito = await BuscarHabitoAsync(id, usuarioId, db);

        if (habito is null)
        {
            return TypedResults.NotFound();
        }

        DateOnly hoy = await hoyDelUsuario.CalcularAsync(usuarioId);

        if (fecha > hoy)
        {
            return Problemas.Regla(TiposDeError.DiaFuturo, "No se puede desmarcar un día futuro.");
        }

        RegistroHabito? registro = await db.RegistroHabitos.FindAsync(habito.Id, fecha);

        if (registro is null)
        {
            return TypedResults.NoContent();
        }
        else
        {
            if (!registro.Desmarcado)
            {
                registro.Desmarcado = true;
                registro.Version = version;
            }
            else
            {
                return TypedResults.NoContent();
            }

        }

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return TypedResults.NoContent();
    }
}