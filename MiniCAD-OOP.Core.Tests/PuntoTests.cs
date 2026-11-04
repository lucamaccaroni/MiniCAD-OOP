using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class PuntoTests
{
    [Theory]
    [InlineData(2, 3)]
    [InlineData(-2, -3)]
    [InlineData(1.25, -3.75)]
    public void Costruttore_ConCoordinateFinite_ConservaXEY(double x, double y)
    {
        var punto = new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), x, y);

        Assert.Equal(x, punto.X);
        Assert.Equal(y, punto.Y);
    }

    [Fact]
    public void Distanza_TraPuntiRestituisceDistanzaEuclidea()
    {
        var primo = new Punto(1, "Primo", Colore.Blu, new Layer("Principale"), 0, 0);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, new Layer("Principale"), 3, 4);

        Assert.Equal(5, primo.Distanza(secondo), 12);
    }

    [Fact]
    public void Distanza_DalloStessoPuntoRestituisceZero()
    {
        var punto = new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), 2.5, -4.25);

        Assert.Equal(0, punto.Distanza(punto));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Costruttore_ConCoordinataXNonFinita_LanciaArgumentOutOfRangeException(double x)
    {
        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), x, 0));

        Assert.Equal("x", errore.ParamName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Costruttore_ConCoordinataYNonFinita_LanciaArgumentOutOfRangeException(double y)
    {
        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), 0, y));

        Assert.Equal("y", errore.ParamName);
    }

    [Fact]
    public void Distanza_ConAltroNullo_LanciaArgumentNullException()
    {
        var punto = new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), 0, 0);

        var errore = Assert.Throws<ArgumentNullException>(() => punto.Distanza(null!));

        Assert.Equal("altro", errore.ParamName);
    }
}
