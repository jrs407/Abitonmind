namespace Abitonmind.Core.Contratos;

/// <summary>
/// Clase que sirve para saber que ha fallado en la aplicación
/// </summary>
public static class TiposDeError
{
    /// <summary>
    /// Constante que sirve para identificar el error ultima frase, para asegurar que siempre haya almenos una frase.
    /// </summary>
    public const string UltimaFrase = "urn:abitonmind:ultima-frase";

    /// <summary>
    /// Constante que sirve para identificar el error anterior no existe, para asegurar que no se crea un habito con un antecesor inexistente.
    /// </summary>
    public const string AnteriorNoExiste = "urn:abitonmind:anterior-no-existe";

    /// <summary>
    /// Constante que sirve para identificar el error ciclo, para asegurar que no hay bucles entre cadenas de habitos.
    /// </summary>
    public const string Ciclo = "urn:abitonmind:ciclo";

    /// <summary>
    /// Constante que sirve para identificar el error despues de si mismo, para asegurar que un habito no sea padre de si mismo.
    /// </summary>
    public const string DespuesDeSiMismo = "urn:abitonmind:despues-de-si-mismo";

    /// <summary>
    /// Constante que sirve para identificar el error anterior archivado, para asegurar que no se crea un habito cuyo antecesor esta archivado.
    /// </summary>
    public const string AnteriorArchivado = "urn:abitonmind:anterior-archivado";

    /// <summary>
    /// Constante que sirve para identificar el error hora y anterior, para asegurar que no puede haber un habito con una hora en especifico, y con padre al mismo tiempo.
    /// </summary>
    public const string HoraYAnterior = "urn:abitonmind:hora-y-anterior";

    /// <summary>
    /// Constante que sirve para identificar el error dias fuera del anterior, para asegurar que un habito hijo, no se haga en días que el padre no hace.
    /// </summary>
    public const string DiasFueraDelAnterior = "urn:abitonmind:dias-fuera-del-anterior";
    
    /// <summary>
    /// Constante que sirve para identificar el error sin dias en cadena, para asegurar que un habito sin dias no pueda ir despues de otro.
    /// </summary>
    public const string SinDiasEnCadena = "urn:abitonmind:sin-dias-en-cadena";

    /// <summary>
    /// Constante que sirve para identificar el error solo hoy, para asegurar que un habito solo se pueda marcar o desmarcar en el dia de hoy del usuario, y no en dias pasados o futuros.
    /// </summary>
    public const string SoloHoy = "urn:abitonmind:solo-hoy";

    /// <summary>
    /// Constante que sirve para identificar el error no toca hoy, para asegurar que no se marque como hecho un habito cuyos dias no incluyen el dia de hoy.
    /// </summary>
    public const string NoTocaHoy = "urn:abitonmind:no-toca-hoy";

    /// <summary>
    /// Constante que sirve para identificar el error id ocupado, para asegurar que no pueda haber 2 elementos con el mismo id.
    /// </summary>
    public const string IdOcupado = "urn:abitonmind:id-ocupado";

    /// <summary>
    /// Constante que sirve para identificar el error id distinto, para asegurar que el id de la ruta y del cuerpo coincidan.
    /// </summary>
    public const string IdDistinto = "urn:abitonmind:id-distinto";
}