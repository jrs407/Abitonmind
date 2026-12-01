using Abitonmind.Core.Entidades;
using Abitonmind.Core.Enumeraciones;
using Abitonmind.Core.Reglas;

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

    /// <summary>
    /// Comprueba que al encadenado se le quitan los dias que su anterior ya no tiene.
    /// </summary>
    [Fact]
    public void RecortarPosteriores_QuitaAlEncadenadoLosDiasQueElAnteriorYaNoTiene()
    {
        var despertar = new Habito { Id = Uno, Nombre = "Despertar", Dias = DiasSemana.Lunes };
        var estirar = new Habito { Id = Dos, Nombre = "Estirar", Dias = DiasSemana.Lunes | DiasSemana.Miercoles, HabitoAntecesorId = Uno };

        var result = Cadena.RecortarPosteriores(despertar, [despertar, estirar], new DateOnly(2026, 11, 26));

        Assert.Equal(DiasSemana.Lunes, estirar.Dias);
        Assert.Equal(new[] { estirar }, result);
    }

    /// <summary>
    /// Comprueba que el encadenado que se queda sin dias se archiva con la fecha que se pasa.
    /// </summary>
    [Fact]
    public void RecortarPosteriores_ArchivaElQueSeQuedaSinDias()
    {
        var hoy = new DateOnly(2026, 11, 26);
        var despertar = new Habito { Id = Uno, Nombre = "Despertar", Dias = DiasSemana.Lunes };
        var estirar = new Habito { Id = Dos, Nombre = "Estirar", Dias = DiasSemana.Miercoles, HabitoAntecesorId = Uno };

        Cadena.RecortarPosteriores(despertar, [despertar, estirar], hoy);

        Assert.Equal(DiasSemana.Ninguno, estirar.Dias);
        Assert.Equal(hoy, estirar.FechaArchivado);
    }

    /// <summary>
    /// Comprueba que el recorte llega tambien a los nietos, no solo a los hijos.
    /// </summary>
    [Fact]
    public void RecortarPosteriores_LlegaHastaLosNietos()
    {
        var despertar = new Habito { Id = Uno, Nombre = "Despertar", Dias = DiasSemana.Lunes };
        var estirar = new Habito { Id = Dos, Nombre = "Estirar", Dias = DiasSemana.Lunes | DiasSemana.Miercoles, HabitoAntecesorId = Uno };
        var meditar = new Habito { Id = Tres, Nombre = "Meditar", Dias = DiasSemana.Miercoles, HabitoAntecesorId = Dos };

        var result = Cadena.RecortarPosteriores(despertar, [despertar, estirar, meditar], new DateOnly(2026, 11, 26));

        Assert.Equal(DiasSemana.Ninguno, meditar.Dias);
        Assert.Equal(new[] { estirar, meditar }, result);
    }

    /// <summary>
    /// Comprueba que si el encadenado solo tiene dias que su anterior sigue teniendo, no se toca ni se devuelve.
    /// </summary>
    [Fact]
    public void RecortarPosteriores_SinCambios_NoDevuelveNada()
    {
        var despertar = new Habito { Id = Uno, Nombre = "Despertar", Dias = DiasSemana.Lunes | DiasSemana.Miercoles };
        var estirar = new Habito { Id = Dos, Nombre = "Estirar", Dias = DiasSemana.Lunes, HabitoAntecesorId = Uno };

        var result = Cadena.RecortarPosteriores(despertar, [despertar, estirar], new DateOnly(2026, 11, 26));

        Assert.Equal(DiasSemana.Lunes, estirar.Dias);
        Assert.Empty(result);
    }

    /// <summary>
    /// Comprueba que un encadenado ya archivado no se recorta ni cambia su fecha de archivado.
    /// </summary>
    [Fact]
    public void RecortarPosteriores_NoTocaLosArchivados()
    {
        var fechaArchivado = new DateOnly(2026, 11, 1);
        var despertar = new Habito { Id = Uno, Nombre = "Despertar", Dias = DiasSemana.Lunes };
        var estirar = new Habito { Id = Dos, Nombre = "Estirar", Dias = DiasSemana.Miercoles, HabitoAntecesorId = Uno, FechaArchivado = fechaArchivado };

        var result = Cadena.RecortarPosteriores(despertar, [despertar, estirar], new DateOnly(2026, 11, 26));

        Assert.Equal(DiasSemana.Miercoles, estirar.Dias);
        Assert.Equal(fechaArchivado, estirar.FechaArchivado);
        Assert.Empty(result);
    }

    /// <summary>
    /// Comprueba que se archiva el habito y toda su cadena con la fecha que se pasa, y que un habito que no va despues de nadie no se toca.
    /// </summary>
    [Fact]
    public void Archivar_ArchivaElHabitoYTodaSuCadena()
    {
        var hoy = new DateOnly(2026, 11, 26);
        var levantarse = new Habito { Id = Uno, Nombre = "Levantarse" };
        var dientes = new Habito { Id = Dos, Nombre = "Dientes", HabitoAntecesorId = Uno };
        var afeitarse = new Habito { Id = Tres, Nombre = "Afeitarse", HabitoAntecesorId = Dos };
        var leer = new Habito { Id = Cuatro, Nombre = "Leer" };

        var result = Cadena.Archivar(levantarse, [levantarse, dientes, afeitarse, leer], hoy);

        Assert.Equal(new[] { levantarse, dientes, afeitarse }, result);
        Assert.All(result, h => Assert.Equal(hoy, h.FechaArchivado));
        Assert.Null(leer.FechaArchivado);
    }

    /// <summary>
    /// Comprueba que un encadenado ya archivado no se devuelve ni cambia su fecha de archivado.
    /// </summary>
    [Fact]
    public void Archivar_NoCambiaLaFechaDeLosYaArchivados()
    {
        var fechaArchivado = new DateOnly(2026, 11, 1);
        var levantarse = new Habito { Id = Uno, Nombre = "Levantarse" };
        var dientes = new Habito { Id = Dos, Nombre = "Dientes", HabitoAntecesorId = Uno, FechaArchivado = fechaArchivado };

        var result = Cadena.Archivar(levantarse, [levantarse, dientes], new DateOnly(2026, 11, 26));

        Assert.Equal(new[] { levantarse }, result);
        Assert.Equal(fechaArchivado, dientes.FechaArchivado);
    }
}