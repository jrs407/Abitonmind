namespace Abitonmind.Core.Entidades;

/// <summary>
/// Un hábito hecho en una fecha concreta
/// </summary>
public class RegistroHabito
{
    /// <summary>
    /// Id del hábito al que hace referencia el registro.
    /// </summary>
    public Guid HabitoId { get; set; }

    /// <summary>
    /// Fecha de realización del hábito.
    /// </summary>
    public DateOnly Fecha { get; set; }

    /// <summary>
    /// Variable para mantener la versión y mejorar trazabilidad.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// Variable que sirve para marcar un registro como desmarcado.
    /// </summary>
    public bool Desmarcado { get; set; }
}