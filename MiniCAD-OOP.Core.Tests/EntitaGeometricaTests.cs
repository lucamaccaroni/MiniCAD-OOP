using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class EntitaGeometricaTests
{
    [Fact]
    public void Costruttore_ConIdNegativo_LanciaArgumentOutOfRangeException()
    {
        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Punto(-1, "Punto", Colore.Blu, new Layer("Principale"), 0, 0));

        Assert.Equal("id", errore.ParamName);
    }

    [Fact]
    public void Costruttore_ConNomeNullo_LanciaArgumentNullException()
    {
        var errore = Assert.Throws<ArgumentNullException>(
            () => new Punto(1, null!, Colore.Blu, new Layer("Principale"), 0, 0));

        Assert.Equal("nome", errore.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Costruttore_ConNomeVuotoOSpazi_LanciaArgumentException(string nome)
    {
        var errore = Assert.Throws<ArgumentException>(
            () => new Punto(1, nome, Colore.Blu, new Layer("Principale"), 0, 0));

        Assert.Equal("nome", errore.ParamName);
    }

    [Fact]
    public void Costruttore_ConLayerNullo_LanciaArgumentNullException()
    {
        var errore = Assert.Throws<ArgumentNullException>(
            () => new Punto(1, "Punto", Colore.Blu, null!, 0, 0));

        Assert.Equal("layer", errore.ParamName);
    }

    [Fact]
    public void Costruttore_ConColoreNonDefinito_LanciaArgumentOutOfRangeException()
    {
        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Punto(1, "Punto", (Colore)int.MaxValue, new Layer("Principale"), 0, 0));

        Assert.Equal("colore", errore.ParamName);
    }

    [Fact]
    public void Costruttore_ConValoriValidi_ConservaMetadati()
    {
        var layer = new Layer("Dettagli");

        var punto = new Punto(42, "Vertice", Colore.Magenta, layer, 1, 2);

        Assert.Equal(42, punto.Id);
        Assert.Equal("Vertice", punto.Nome);
        Assert.Equal(Colore.Magenta, punto.Colore);
        Assert.Same(layer, punto.Layer);
    }

    [Fact]
    public void CopiaTraslata_AggiornaCoordinateEServeNuovoPuntoConMetadatiConservati()
    {
        var layer = new Layer("Dettagli");
        var originale = new Punto(42, "Vertice", Colore.Magenta, layer, 1.25, -2.5);

        var copia = originale.CopiaTraslata(2.5, 4.75);

        Assert.NotSame(originale, copia);
        Assert.Equal(3.75, copia.X, 12);
        Assert.Equal(2.25, copia.Y, 12);
        Assert.Equal(42, copia.Id);
        Assert.Equal("Vertice", copia.Nome);
        Assert.Equal(Colore.Magenta, copia.Colore);
        Assert.Same(layer, copia.Layer);
    }

    [Fact]
    public void CopiaTraslata_NonModificaIlPuntoOriginale()
    {
        var originale = new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), -3.5, 7.25);

        _ = originale.CopiaTraslata(10, -2);

        Assert.Equal(-3.5, originale.X);
        Assert.Equal(7.25, originale.Y);
    }

    [Theory]
    [InlineData(double.NaN, 0, "deltaX")]
    [InlineData(double.PositiveInfinity, 0, "deltaX")]
    [InlineData(double.NegativeInfinity, 0, "deltaX")]
    [InlineData(0, double.NaN, "deltaY")]
    [InlineData(0, double.PositiveInfinity, "deltaY")]
    [InlineData(0, double.NegativeInfinity, "deltaY")]
    public void CopiaTraslata_ConDeltaNonFinito_LanciaArgumentOutOfRangeException(
        double deltaX,
        double deltaY,
        string nomeParametro)
    {
        var punto = new Punto(1, "Punto", Colore.Blu, new Layer("Principale"), 0, 0);

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => punto.CopiaTraslata(deltaX, deltaY));

        Assert.Equal(nomeParametro, errore.ParamName);
    }

    [Fact]
    public void CopiaTraslata_ConOverflowDellaCoordinata_LanciaArgumentOutOfRangeException()
    {
        var punto = new Punto(
            1,
            "Punto",
            Colore.Blu,
            new Layer("Principale"),
            double.MaxValue,
            0);

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => punto.CopiaTraslata(double.MaxValue, 0));

        Assert.Equal("x", errore.ParamName);
    }
}
