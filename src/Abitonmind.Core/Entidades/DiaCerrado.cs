namespace Abitonmind.Core.Entidades;

/// <summary>
/// Clase que sirve para guardar los datos de días concretos, actualmente sirve para saber si ese día se cumplió.
/// </summary>
public class DiaCerrado
{

    /// <summary>
    /// Usuario que va asociado el día cerrado.
    /// </summary>
    public string UsuarioId { get; set; } = string.Empty;

    /// <summary>
    /// Fecha del día en el que se cerró.
    /// </summary>
    public DateOnly Fecha { get; set; }

    /// <summary>
    /// Dice si un día se cumplió.
    /// </summary>
    public bool SeCumplio { get; set; }

    /// <summary>
    /// Variable para mantener la versión y mejorar trazabilidad.
    /// </summary>
    public long Version { get; set; }
}