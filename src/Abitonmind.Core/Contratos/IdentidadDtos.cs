using System.ComponentModel.DataAnnotations;
using Abitonmind.Core.Reglas;

namespace Abitonmind.Core.Contratos;

/// <summary>
/// Es lo que envia la app para editar la identidad.
/// </summary>
/// <param name="Identidad"></param>
public record GuardarIdentidadDto([MaxLength(Limites.Identidad, ErrorMessage = "La identidad es demasiado larga")]
                            string? Identidad)
{
    /// <summary>
    /// La identidad, sin espacios al principio ni al final. Si solo tenía espacios, queda en null.
    /// </summary>
    public string? Identidad { get; init; } = Textos.Limpio(Identidad);
}

/// <summary>
/// Sirve para leer una identidad.
/// </summary>
/// <param name="Identidad"></param>
public record IdentidadDto(string? Identidad, long Version);
