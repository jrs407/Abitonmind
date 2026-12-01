using Abitonmind.Core.Entidades;
using Abitonmind.Core.Enumeraciones;

namespace Abitonmind.Core.Reglas;

/// <summary>
/// Clase estática que sirve para hacer comprobaciones sobre cadenas de hábitos.
/// </summary>
public static class Cadena
{
    /// <summary>
    /// La idea es partir de un id de un antecesor y tratar de deducir, si se forma un ciclo con ese habito, recorriendo la cadena.
    /// </summary>
    /// <param name="habitoId"></param>
    /// <param name="habitoAntecesorId"></param>
    /// <param name="cadena"></param>
    /// <returns></returns>
    public static bool ProvocaCiclo(Guid habitoId, Guid habitoAntecesorId, IReadOnlyDictionary<Guid, Guid?> cadena)
    {
        Guid? actual = habitoAntecesorId;
        int pasos = 0;

        while (actual is not null)
        {
            if (actual == habitoId)
            {
                return true;
            }

            if (pasos++ > cadena.Count)
            {
                return true;
            }

            actual = cadena.GetValueOrDefault(actual.Value);
        }

        return false;
    }

    /// <summary>
    /// Dado la lista de habitos que tiene un usuario y un id de un habito concreto, se obtienen todos los hábitos posteriores a este.
    /// </summary>
    /// <param name="habitoId"></param>
    /// <param name="antecesores"></param>
    /// <returns></returns>
    public static List<Guid> HabitosPosteriores(Guid habitoId, IReadOnlyDictionary<Guid, Guid?> antecesores)
    {
        var cola = new Queue<Guid>();
        List<Guid> result = new List<Guid>();

        cola.Enqueue(habitoId);

        ILookup<Guid?, Guid> posterioresDe = antecesores.ToLookup(a => a.Value, a => a.Key);

        while (cola.Count > 0)
        {
            Guid actual = cola.Dequeue();

            foreach (Guid idPosterior in posterioresDe[actual])
            {
                cola.Enqueue(idPosterior);
                result.Add(idPosterior);
            }

        }

        return result;
    }

    /// <summary>
    /// Método que modifica los hijos de un padre, para ajustar los días de sus hijos conforme a los del padre.
    /// </summary>
    /// <param name="habito"></param>
    /// <param name="habitos"></param>
    /// <param name="hoy"></param>
    /// <returns></returns>
    public static List<Habito> RecortarPosteriores(Habito habito, IReadOnlyCollection<Habito> habitos, DateOnly hoy)
    {
        List<Habito> result = new List<Habito>();

        foreach (Habito siguiente in PosterioresSinArchivar(habito, habitos))
        {
            DiasSemana diasSemana = siguiente.Dias & habito.Dias;

            if (diasSemana == siguiente.Dias)
            {
                continue;
            }

            siguiente.Dias = diasSemana;

            if (siguiente.Dias == DiasSemana.Ninguno)
            {
                siguiente.FechaArchivado = hoy;
            }

            result.Add(siguiente);
        }

        return result;
    }

    /// <summary>
    /// Método que archiva un habito y los hijos de ese habito
    /// </summary>
    /// <param name="habito"></param>
    /// <param name="habitos"></param>
    /// <param name="hoy"></param>
    /// <returns></returns>
    public static List<Habito> Archivar(Habito habito, IReadOnlyCollection<Habito> habitos, DateOnly hoy)
    {
        List<Habito> habitosArchivados = [habito, .. PosterioresSinArchivar(habito, habitos)];

        foreach (Habito habitoArchivar in habitosArchivados)
        {
            habitoArchivar.FechaArchivado = hoy;
        }

        return habitosArchivados;
    }

    /// <summary>
    /// Los habitos que van después de uno y que no están archivados.
    /// </summary>
    /// <param name="habito"></param>
    /// <param name="habitos"></param>
    /// <returns></returns>
    private static List<Habito> PosterioresSinArchivar(Habito habito, IReadOnlyCollection<Habito> habitos)
    {
        Dictionary<Guid, Guid?> anteriores = habitos.ToDictionary(h => h.Id, h => h.HabitoAntecesorId);
        HashSet<Guid> idsPosteriores = HabitosPosteriores(habito.Id, anteriores).ToHashSet();

        return habitos.Where(h => idsPosteriores.Contains(h.Id) && h.FechaArchivado is null).ToList();
    }

}