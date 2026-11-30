using Abitonmind.Core;

namespace Abitonmind.Tests;

public class CadenaTest
{
    // Ids fijos para los tests: se ordenan igual que los números 1, 2, 3 y 4.
    private static readonly Guid Uno = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Dos = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Tres = new("00000000-0000-0000-0000-000000000003");
    private static readonly Guid Cuatro = new("00000000-0000-0000-0000-000000000004");

    /// <summary>
    /// Comprueba que un habito, no pueda tener como padre, a si mismo.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveTrue_SiADespuesDeSiMismo()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno };

        var result = Cadena.ProvocaCiclo(Uno, Uno, antecesores);

        Assert.True(result);
    }

    /// <summary>
    /// Comprueba que si B, va despues de A, de true si se comprueba si A va despues de B
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveTrue_SiSePoneElHijoComoPadre()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno };

        var result = Cadena.ProvocaCiclo(Uno, Dos, antecesores);

        Assert.True(result);
    }

    /// <summary>
    /// Comprueba que aunque haya una serie de habitos por medio, se sigue provocando un bucle como en ProvocaCiclo_DevuelveTrue_SiSePoneElHijoComoPadre.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveTrue_SiSePoneElNietoComoPadre()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Dos };

        var result = Cadena.ProvocaCiclo(Uno, Tres, antecesores);

        Assert.True(result);
    }

    /// <summary>
    /// Comprueba que dos habitos independientes de false.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveFalse_SiDosHabitosIndependientes()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = null };

        var result = Cadena.ProvocaCiclo(Uno, Dos, antecesores);

        Assert.False(result);
    }

    /// <summary>
    /// Comprueba que de false si se introduce una secuencia correcta de habitos.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveFalse_SiSePoneSecuenciaCorrecta()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Dos };

        var result = Cadena.ProvocaCiclo(Tres, Uno, antecesores);

        Assert.False(result);
    }

    /// <summary>
    /// Test que comprueba que un habito independiente, siga devolviendo false a pesar de recorrer una cadena larga.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveFalse_SiSePoneSecuenciaLargaHabitoIndependiente()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Dos, [Cuatro] = null };

        var result = Cadena.ProvocaCiclo(Cuatro, Tres, antecesores);

        Assert.False(result);
    }

    /// <summary>
    /// Comprueba que en el caso de que hubiese un fallo en la BD, sigue detectando ciclos.
    /// </summary>
    [Fact]
    public void ProvocaCiclo_DevuelveTrue_ComprobacionSeguridad()
    {
        var antecesores = new Dictionary<Guid, Guid?> { [Uno] = Dos, [Dos] = Uno, [Tres] = null };

        var result = Cadena.ProvocaCiclo(Tres, Uno, antecesores);

        Assert.True(result);
    }

    /// <summary>
    /// Comprueba que devuelve los hijos de un habito en cadena.
    /// </summary>
    [Fact]
    public void HabitosPosteriores_Devuelve2y3_CompruebaQueDevuelveLaListadeHabitosPosterioresEnCadena()
    {
        var habitos = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Dos };

        var result = Cadena.HabitosPosteriores(Uno, habitos);

        Assert.Equal(new[] { Dos, Tres }, result.Order());
    }

    /// <summary>
    /// Comprueba que devuelve los hijos de un habito en dos ramas distintas.
    /// </summary>
    [Fact]
    public void HabitosPosteriores_Devuelve2y3_CompruebaQueDevuelveLaListadeHabitosPosterioresDosHijos()
    {
        var habitos = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Uno };

        var result = Cadena.HabitosPosteriores(Uno, habitos);

        Assert.Equal(new[] { Dos, Tres }, result.Order());
    }

    /// <summary>
    /// Comprueba que devuelve una lista vacia si un habito no tiene hijos.
    /// </summary>
    [Fact]
    public void HabitosPosteriores_DevuelveListaVacia_CompruebaQueDevuelveLaListaVaciaDeUnHabitoSinHijos()
    {
        var habitos = new Dictionary<Guid, Guid?> { [Uno] = null };

        List<Guid> result = Cadena.HabitosPosteriores(Uno, habitos);

        Assert.Empty(result);
    }

    /// <summary>
    /// Comprueba que devuelve solamente el habito posterior.
    /// </summary>
    [Fact]
    public void HabitosPosteriores_Devuelve3_CompruebaQueSoloDevuelvaElPosterior()
    {
        var habitos = new Dictionary<Guid, Guid?> { [Uno] = null, [Dos] = Uno, [Tres] = Dos, [Cuatro] = null };

        List<Guid> result = Cadena.HabitosPosteriores(Dos, habitos);

        Assert.Equal(new[] { Tres }, result.Order());
    }
}