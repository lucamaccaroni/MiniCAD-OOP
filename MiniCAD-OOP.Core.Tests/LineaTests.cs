using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class LineaTests
{
    [Fact]
    public void Costruttore_ConEstremiValidi_ConservaInizioEFine()
    {
        var layer = new Layer("Principale");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, 1.5, -2);
        var fine = new Punto(2, "Fine", Colore.Rosso, layer, 4.5, 2);

        var linea = new Linea(3, "Linea", Colore.Verde, layer, inizio, fine);

        Assert.Same(inizio, linea.Inizio);
        Assert.Same(fine, linea.Fine);
    }

    [Fact]
    public void Lunghezza_ConEstremiSeparatiRestituisceDistanzaEuclidea()
    {
        var layer = new Layer("Principale");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, 0, 0);
        var fine = new Punto(2, "Fine", Colore.Rosso, layer, 3, 4);
        var linea = new Linea(3, "Linea", Colore.Verde, layer, inizio, fine);

        Assert.Equal(5, linea.Lunghezza(), 12);
    }

    [Fact]
    public void Costruttore_ConEstremiCoincidenti_EAmmessoELunghezzaZero()
    {
        var layer = new Layer("Principale");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, 2, -3);
        var fine = new Punto(2, "Fine", Colore.Rosso, layer, 2, -3);

        var linea = new Linea(3, "Linea", Colore.Verde, layer, inizio, fine);

        Assert.Equal(0, linea.Lunghezza());
    }

    [Fact]
    public void Costruttore_ConInizioNullo_LanciaArgumentNullException()
    {
        var layer = new Layer("Principale");
        var fine = new Punto(2, "Fine", Colore.Rosso, layer, 1, 1);

        var errore = Assert.Throws<ArgumentNullException>(
            () => new Linea(3, "Linea", Colore.Verde, layer, null!, fine));

        Assert.Equal("inizio", errore.ParamName);
    }

    [Fact]
    public void Costruttore_ConFineNullo_LanciaArgumentNullException()
    {
        var layer = new Layer("Principale");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, 0, 0);

        var errore = Assert.Throws<ArgumentNullException>(
            () => new Linea(3, "Linea", Colore.Verde, layer, inizio, null!));

        Assert.Equal("fine", errore.ParamName);
    }

    [Fact]
    public void Lunghezza_NonModificaIPuntiOriginali()
    {
        var layer = new Layer("Principale");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, -1.5, 2.25);
        var fine = new Punto(2, "Fine", Colore.Rosso, layer, 3.5, -4.75);
        var linea = new Linea(3, "Linea", Colore.Verde, layer, inizio, fine);

        Assert.Equal(Math.Sqrt(74), linea.Lunghezza(), 12);

        Assert.Same(inizio, linea.Inizio);
        Assert.Same(fine, linea.Fine);
        Assert.Equal(-1.5, inizio.X);
        Assert.Equal(2.25, inizio.Y);
        Assert.Equal(3.5, fine.X);
        Assert.Equal(-4.75, fine.Y);
    }
}
