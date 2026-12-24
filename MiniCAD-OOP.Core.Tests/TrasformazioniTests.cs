using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class TrasformazioniTests
{
    [Theory]
    [InlineData(2, -3)]
    [InlineData(-2, 3)]
    [InlineData(5, 0)]
    [InlineData(0, -4)]
    [InlineData(0, 0)]
    public void Punto_CopiaTraslata_CreaCopiaConCoordinateEMetadatiCorretti(
        double deltaX,
        double deltaY)
    {
        var layer = new Layer("Punti");
        var originale = new Punto(7, "Origine", Colore.Magenta, layer, 1.5, -2.25);

        var copia = originale.CopiaTraslata(deltaX, deltaY);

        Assert.NotSame(originale, copia);
        Assert.Equal(originale.X + deltaX, copia.X, 12);
        Assert.Equal(originale.Y + deltaY, copia.Y, 12);
        Assert.Equal(7, copia.Id);
        Assert.Equal("Origine", copia.Nome);
        Assert.Equal(Colore.Magenta, copia.Colore);
        Assert.Same(layer, copia.Layer);
        Assert.Equal(1.5, originale.X);
        Assert.Equal(-2.25, originale.Y);
    }

    [Theory]
    [InlineData(2, -3)]
    [InlineData(-2, 3)]
    [InlineData(5, 0)]
    [InlineData(0, -4)]
    [InlineData(0, 0)]
    public void Linea_CopiaTraslata_CreaLineaConNuoviEstremiEMetadatiCorretti(
        double deltaX,
        double deltaY)
    {
        var layer = new Layer("Linee");
        var inizio = new Punto(1, "Inizio", Colore.Blu, layer, 1.5, -2.25);
        var fine = new Punto(2, "Fine", Colore.Verde, layer, 4.5, 1.75);
        var originale = new Linea(3, "Segmento", Colore.Rosso, layer, inizio, fine);
        var lunghezzaOriginale = originale.Lunghezza();

        var copia = originale.CopiaTraslata(deltaX, deltaY);

        Assert.NotSame(originale, copia);
        Assert.NotSame(inizio, copia.Inizio);
        Assert.NotSame(fine, copia.Fine);
        Assert.Equal(inizio.X + deltaX, copia.Inizio.X, 12);
        Assert.Equal(inizio.Y + deltaY, copia.Inizio.Y, 12);
        Assert.Equal(fine.X + deltaX, copia.Fine.X, 12);
        Assert.Equal(fine.Y + deltaY, copia.Fine.Y, 12);
        Assert.Equal(1, copia.Inizio.Id);
        Assert.Equal("Inizio", copia.Inizio.Nome);
        Assert.Equal(Colore.Blu, copia.Inizio.Colore);
        Assert.Same(layer, copia.Inizio.Layer);
        Assert.Equal(2, copia.Fine.Id);
        Assert.Equal("Fine", copia.Fine.Nome);
        Assert.Equal(Colore.Verde, copia.Fine.Colore);
        Assert.Same(layer, copia.Fine.Layer);
        Assert.Equal(3, copia.Id);
        Assert.Equal("Segmento", copia.Nome);
        Assert.Equal(Colore.Rosso, copia.Colore);
        Assert.Same(layer, copia.Layer);
        Assert.Equal(lunghezzaOriginale, copia.Lunghezza(), 10);
        Assert.Same(inizio, originale.Inizio);
        Assert.Same(fine, originale.Fine);
        Assert.Equal(1.5, inizio.X);
        Assert.Equal(-2.25, inizio.Y);
        Assert.Equal(4.5, fine.X);
        Assert.Equal(1.75, fine.Y);
    }

    [Theory]
    [MemberData(nameof(CasiTraslazioneFigure))]
    public void Figura_CopiaTraslata_CreaStessoTipoConVerticiEMetadatiConservati(
        string tipo,
        double deltaX,
        double deltaY)
    {
        var layer = new Layer("Figure");
        var originale = CreaFigura(tipo, layer);
        var verticiOriginali = originale.Vertici.ToArray();
        var coordinateOriginali = verticiOriginali
            .Select(punto => (punto.X, punto.Y))
            .ToArray();
        var areaOriginale = originale.Area();
        var perimetroOriginale = originale.Perimetro();

        var copia = originale.CopiaTraslata(deltaX, deltaY);

        Assert.NotSame(originale, copia);
        Assert.IsType(originale.GetType(), copia);
        Assert.Equal(originale.Id, copia.Id);
        Assert.Equal(originale.Nome, copia.Nome);
        Assert.Equal(originale.Colore, copia.Colore);
        Assert.Same(layer, copia.Layer);
        Assert.Equal(verticiOriginali.Length, copia.Vertici.Count);

        for (var indice = 0; indice < verticiOriginali.Length; indice++)
        {
            var verticeOriginale = verticiOriginali[indice];
            var verticeCopia = copia.Vertici[indice];

            Assert.NotSame(verticeOriginale, verticeCopia);
            Assert.Equal(coordinateOriginali[indice].X + deltaX, verticeCopia.X, 10);
            Assert.Equal(coordinateOriginali[indice].Y + deltaY, verticeCopia.Y, 10);
            Assert.Equal(verticeOriginale.Id, verticeCopia.Id);
            Assert.Equal(verticeOriginale.Nome, verticeCopia.Nome);
            Assert.Equal(verticeOriginale.Colore, verticeCopia.Colore);
            Assert.Same(verticeOriginale.Layer, verticeCopia.Layer);
            Assert.Same(verticeOriginale, originale.Vertici[indice]);
            Assert.Equal(coordinateOriginali[indice].X, verticeOriginale.X);
            Assert.Equal(coordinateOriginali[indice].Y, verticeOriginale.Y);
        }

        Assert.Equal(areaOriginale, copia.Area(), 10);
        Assert.Equal(perimetroOriginale, copia.Perimetro(), 10);
    }

    public static IEnumerable<object[]> CasiTraslazioneFigure()
    {
        var traslazioni = new (double X, double Y)[]
        {
            (2, -3),
            (-2, 3),
            (5, 0),
            (0, -4),
            (0, 0)
        };

        foreach (var tipo in new[] { "Triangolo", "Rettangolo", "Quadrato" })
        {
            foreach (var traslazione in traslazioni)
            {
                yield return [tipo, traslazione.X, traslazione.Y];
            }
        }
    }

    [Theory]
    [MemberData(nameof(CasiDeltaNonFiniti))]
    public void CopiaTraslata_ConDeltaNonFinito_LanciaArgumentOutOfRangeException(
        string tipo,
        double deltaX,
        double deltaY,
        string nomeParametro)
    {
        var entita = CreaEntita(tipo);

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => entita.CopiaTraslata(deltaX, deltaY));

        Assert.Equal(nomeParametro, errore.ParamName);
    }

    public static IEnumerable<object[]> CasiDeltaNonFiniti()
    {
        var deltaNonFiniti = new (double X, double Y, string NomeParametro)[]
        {
            (double.NaN, 0, "deltaX"),
            (double.PositiveInfinity, 0, "deltaX"),
            (double.NegativeInfinity, 0, "deltaX"),
            (0, double.NaN, "deltaY"),
            (0, double.PositiveInfinity, "deltaY"),
            (0, double.NegativeInfinity, "deltaY")
        };

        foreach (var tipo in new[] { "Punto", "Linea", "Triangolo", "Rettangolo", "Quadrato" })
        {
            foreach (var delta in deltaNonFiniti)
            {
                yield return [tipo, delta.X, delta.Y, delta.NomeParametro];
            }
        }
    }

    [Theory]
    [InlineData("Punto")]
    [InlineData("Linea")]
    [InlineData("Triangolo")]
    [InlineData("Rettangolo")]
    [InlineData("Quadrato")]
    public void CopiaTraslata_ConOverflowDiUnaCoordinata_LanciaArgumentOutOfRangeException(
        string tipo)
    {
        var entita = CreaEntitaConCoordinataMassima(tipo);

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => entita.CopiaTraslata(double.MaxValue, 0));

        Assert.Equal("x", errore.ParamName);
    }

    private static EntitaGeometrica CreaEntita(string tipo)
    {
        var layer = new Layer("Test");
        return tipo switch
        {
            "Punto" => new Punto(1, "Punto", Colore.Blu, layer, 1, 2),
            "Linea" => new Linea(
                1,
                "Linea",
                Colore.Rosso,
                layer,
                CreaPunto(1, 1, 2, layer),
                CreaPunto(2, 4, 5, layer)),
            _ => CreaFigura(tipo, layer)
        };
    }

    private static EntitaGeometrica CreaEntitaConCoordinataMassima(string tipo)
    {
        var layer = new Layer("Limite");
        return tipo switch
        {
            "Punto" => new Punto(1, "Punto", Colore.Blu, layer, double.MaxValue, 0),
            "Linea" => new Linea(
                1,
                "Linea",
                Colore.Rosso,
                layer,
                CreaPunto(1, double.MaxValue, 0, layer),
                CreaPunto(2, 0, 0, layer)),
            "Triangolo" => CreaFigura(
                tipo,
                layer,
                (double.MaxValue, 0),
                (0, 0),
                (0, double.MaxValue)),
            "Rettangolo" => CreaFigura(
                tipo,
                layer,
                (0, 0),
                (double.MaxValue, 0),
                (double.MaxValue, 1),
                (0, 1)),
            "Quadrato" => CreaFigura(
                tipo,
                layer,
                (0, 0),
                (double.MaxValue, 0),
                (double.MaxValue, double.MaxValue),
                (0, double.MaxValue)),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo non supportato.")
        };
    }

    private static FiguraGeometrica CreaFigura(string tipo, Layer layer)
    {
        return tipo switch
        {
            "Triangolo" => CreaFigura(
                tipo,
                layer,
                (0, 0),
                (4, 0),
                (0, 3)),
            "Rettangolo" => CreaFigura(
                tipo,
                layer,
                (1, 2),
                (4, 6),
                (0, 9),
                (-3, 5)),
            "Quadrato" => CreaFigura(
                tipo,
                layer,
                (0, 2),
                (2, 0),
                (0, -2),
                (-2, 0)),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo non supportato.")
        };
    }

    private static FiguraGeometrica CreaFigura(
        string tipo,
        Layer layer,
        params (double X, double Y)[] coordinate)
    {
        var vertici = coordinate
            .Select((punto, indice) => CreaPunto(indice + 1, punto.X, punto.Y, layer))
            .ToArray();

        return tipo switch
        {
            "Triangolo" => new Triangolo(10, tipo, Colore.Giallo, layer, vertici),
            "Rettangolo" => new Rettangolo(10, tipo, Colore.Ciano, layer, vertici),
            "Quadrato" => new Quadrato(10, tipo, Colore.Magenta, layer, vertici),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo non supportato.")
        };
    }

    private static Punto CreaPunto(int id, double x, double y, Layer layer)
    {
        return new Punto(id, $"Vertice{id}", Colore.Verde, layer, x, y);
    }
}
