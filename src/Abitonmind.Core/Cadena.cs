namespace Abitonmind.Core;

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

        while(cola.Count > 0)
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
}