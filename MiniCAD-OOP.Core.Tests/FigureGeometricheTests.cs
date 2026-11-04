using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class FigureGeometricheTests
{
    [Fact]
    public void FiguraGeometrica_ConListaVerticiNulla_LanciaArgumentNullException()
    {
        var errore = Assert.Throws<ArgumentNullException>(
            () => CreaTriangolo((IEnumerable<Punto>)null!));

        Assert.Equal("vertici", errore.ParamName);
    }

    [Fact]
    public void FiguraGeometrica_ConNumeroVerticiErrato_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaTriangolo(CreaPunti((0, 0), (1, 0))));

        Assert.Equal("vertici", errore.ParamName);
    }

    [Fact]
    public void FiguraGeometrica_ConVerticeNullo_LanciaArgumentException()
    {
        var punti = new[]
        {
            CreaPunto(0, 0),
            null!,
            CreaPunto(0, 1)
        };

        var errore = Assert.Throws<ArgumentException>(() => CreaTriangolo(punti));

        Assert.Equal("vertici", errore.ParamName);
    }

    [Fact]
    public void FiguraGeometrica_ConCoordinateDuplicateNonConsecutive_LanciaArgumentException()
    {
        var vertici = CreaPunti((0, 0), (3, 0), (0, 0), (0, 4));

        var errore = Assert.Throws<ArgumentException>(
            () => CreaRettangolo(vertici));

        Assert.Equal("vertici", errore.ParamName);
    }

    [Fact]
    public void FiguraGeometrica_EsponeVerticiInSolaLettura()
    {
        var primo = CreaPunto(0, 0);
        var figura = CreaTriangolo(primo, CreaPunto(3, 0), CreaPunto(0, 4));
        var vertici = Assert.IsAssignableFrom<IList<Punto>>(figura.Vertici);

        Assert.Throws<NotSupportedException>(() => vertici[0] = CreaPunto(1, 1));
        Assert.Same(primo, figura.Vertici[0]);
    }

    [Fact]
    public void FiguraGeometrica_ConservaOrdineDeiVertici()
    {
        var vertici = CreaPunti((0, 0), (3, 0), (0, 4));

        var triangolo = CreaTriangolo(vertici);

        Assert.Equal(vertici, triangolo.Vertici);
        for (var indice = 0; indice < vertici.Length; indice++)
        {
            Assert.Same(vertici[indice], triangolo.Vertici[indice]);
        }
    }

    [Theory]
    [InlineData(0, 0, 3, 0, 0, 4, 6, 12)]
    [InlineData(0, 0, 0, 4, 3, 0, 6, 12)]
    [InlineData(-2, 0, 2, 0, 0, 3, 6, 4 + 2 * 3.605551275463989)]
    public void Triangolo_ConVerticiValidi_CalcolaAreaEPerimetro(
        double x1,
        double y1,
        double x2,
        double y2,
        double x3,
        double y3,
        double areaAttesa,
        double perimetroAtteso)
    {
        var triangolo = CreaTriangolo(
            CreaPunti((x1, y1), (x2, y2), (x3, y3)));

        Assert.Equal(areaAttesa, triangolo.Area(), 10);
        Assert.Equal(perimetroAtteso, triangolo.Perimetro(), 10);
    }

    [Fact]
    public void Triangolo_ConVerticiAllineati_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaTriangolo(CreaPunti((0, 0), (2, 2), (4, 4))));

        Assert.Contains("allineati", errore.Message);
    }

    [Fact]
    public void Triangolo_ConVerticiCoincidenti_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaTriangolo(CreaPunti((0, 0), (3, 0), (0, 0))));

        Assert.Equal("vertici", errore.ParamName);
    }

    [Theory]
    [InlineData(0, 0, 6, 0, 6, 3, 0, 3, 18, 18)]
    [InlineData(0, 0, 0, 2, -3, 2, -3, 0, 6, 10)]
    [InlineData(1, 2, 4, 6, 0, 9, -3, 5, 25, 20)]
    public void Rettangolo_ConVerticiValidi_CalcolaAreaEPerimetro(
        double x1,
        double y1,
        double x2,
        double y2,
        double x3,
        double y3,
        double x4,
        double y4,
        double areaAttesa,
        double perimetroAtteso)
    {
        var rettangolo = CreaRettangolo(
            CreaPunti((x1, y1), (x2, y2), (x3, y3), (x4, y4)));

        Assert.Equal(areaAttesa, rettangolo.Area(), 10);
        Assert.Equal(perimetroAtteso, rettangolo.Perimetro(), 10);
    }

    [Fact]
    public void Rettangolo_ConAngoliNonRetti_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaRettangolo(CreaPunti((0, 0), (4, 0), (5, 2), (1, 2))));

        Assert.Contains("angoli retti", errore.Message);
    }

    [Fact]
    public void Rettangolo_ConVerticiFuoriOrdineDiContorno_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaRettangolo(CreaPunti((0, 0), (4, 0), (0, 3), (4, 3))));

        Assert.Contains("angoli retti", errore.Message);
    }

    [Theory]
    [InlineData(0, 0, 2, 0, 2, 2, 0, 2, 4, 8)]
    [InlineData(0, 2, 2, 0, 0, -2, -2, 0, 8, 8 * 1.4142135623730951)]
    public void Quadrato_ConVerticiValidi_CalcolaAreaEPerimetro(
        double x1,
        double y1,
        double x2,
        double y2,
        double x3,
        double y3,
        double x4,
        double y4,
        double areaAttesa,
        double perimetroAtteso)
    {
        var quadrato = CreaQuadrato(
            CreaPunti((x1, y1), (x2, y2), (x3, y3), (x4, y4)));

        Assert.Equal(areaAttesa, quadrato.Area(), 10);
        Assert.Equal(perimetroAtteso, quadrato.Perimetro(), 10);
    }

    [Fact]
    public void Quadrato_ConLatiDiLunghezzaDiversa_LanciaArgumentException()
    {
        var errore = Assert.Throws<ArgumentException>(
            () => CreaQuadrato(CreaPunti((0, 0), (4, 0), (4, 2), (0, 2))));

        Assert.Contains("lunghezza uguale", errore.Message);
    }

    [Theory]
    [MemberData(nameof(OrdiniAlternativiDiQuadrato))]
    public void Quadrato_AccettaOrdineCiclicoEOppostoDeiVertici(
        (double X, double Y)[] vertici)
    {
        var quadrato = CreaQuadrato(CreaPunti(vertici));

        Assert.Equal(4, quadrato.Area(), 10);
        Assert.Equal(8, quadrato.Perimetro(), 10);
    }

    public static IEnumerable<object[]> OrdiniAlternativiDiQuadrato()
    {
        yield return
        [
            new (double X, double Y)[] { (2, 2), (0, 2), (0, 0), (2, 0) }
        ];
        yield return
        [
            new (double X, double Y)[] { (0, 0), (0, 2), (2, 2), (2, 0) }
        ];
    }

    private static Triangolo CreaTriangolo(params Punto[] vertici)
    {
        return CreaTriangolo((IEnumerable<Punto>)vertici);
    }

    private static Triangolo CreaTriangolo(IEnumerable<Punto> vertici)
    {
        return new Triangolo(1, "Triangolo", Colore.Blu, new Layer("Test"), vertici);
    }

    private static Rettangolo CreaRettangolo(IEnumerable<Punto> vertici)
    {
        return new Rettangolo(1, "Rettangolo", Colore.Verde, new Layer("Test"), vertici);
    }

    private static Quadrato CreaQuadrato(IEnumerable<Punto> vertici)
    {
        return new Quadrato(1, "Quadrato", Colore.Rosso, new Layer("Test"), vertici);
    }

    private static Punto[] CreaPunti(params (double X, double Y)[] coordinate)
    {
        return coordinate
            .Select((punto, indice) => CreaPunto(punto.X, punto.Y, indice + 1))
            .ToArray();
    }

    private static Punto CreaPunto(double x, double y, int id = 1)
    {
        return new Punto(id, $"Vertice{id}", Colore.Nero, new Layer("Test"), x, y);
    }
}
