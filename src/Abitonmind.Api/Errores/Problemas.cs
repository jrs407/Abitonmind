using Microsoft.AspNetCore.Http.HttpResults;

namespace Abitonmind.Api.Errores;

/// <summary>
/// Clase que sirve para centralizar los metodos relacionados con errores
/// </summary>
public static class Problemas
{
    /// <summary>
    /// Devuelve error 400 con su tipo.
    /// </summary>
    /// <param name="tipo"></param>
    /// <param name="titulo"></param>
    /// <returns></returns>
    public static ProblemHttpResult Regla(string tipo, string titulo)
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, type: tipo, title: titulo);
    }

    /// <summary>
    /// Devuelve error 409 con su tipo.
    /// </summary>
    /// <param name="tipo"></param>
    /// <param name="titulo"></param>
    /// <returns></returns>
    public static ProblemHttpResult Conflicto(string tipo, string titulo)
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, type: tipo, title: titulo);
    }

    /// <summary>
    /// Devuelve error 412 con su tipo.
    /// </summary>
    /// <param name="tipo"></param>
    /// <param name="titulo"></param>
    /// <returns></returns>
    public static ProblemHttpResult Precondicion(string tipo, string titulo)
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status412PreconditionFailed, type: tipo, title: titulo);
    }

    /// <summary>
    /// Devuelve error 428 con su tipo.
    /// </summary>
    /// <param name="tipo"></param>
    /// <param name="titulo"></param>
    /// <returns></returns>
    public static ProblemHttpResult FaltaPrecondicion(string tipo, string titulo)
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status428PreconditionRequired, type: tipo, title: titulo);
    }
}