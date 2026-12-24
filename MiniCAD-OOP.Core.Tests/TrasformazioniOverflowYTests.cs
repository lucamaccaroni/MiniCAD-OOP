using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class TrasformazioniOverflowYTests
{
    [Theory]
    [InlineData("Punto")]
    [InlineData("Linea")]
    [InlineData("Triangolo")]
    [InlineData("Rettangolo")]
    [InlineData("Quadrato")]
    public void CopiaTraslata_ConOverflowCoordinataY_LanciaArgumentOutOfRangeException(
        string tipo)
    {
        var entita = CreaEntitaConCoordinataYMassima(tipo);

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => entita.CopiaTraslata(0, double.MaxValue));

        Assert.Equal("y", errore.ParamName);
    }

    private static EntitaGeometrica CreaEntitaConCoordinataYMassima(string tipo)
    {
        var layer = new Layer("Limite");
        return tipo switch
        {
            "Punto" => new Punto(1, "Punto", Colore.Blu, layer, 0, double.MaxValue),
            "Linea" => new Linea(
                1,
                "Linea",
                Colore.Rosso,
                layer,
                CreaPunto(1, 0, double.MaxValue, layer),
                CreaPunto(2, 0, 0, layer)),
            "Triangolo" => CreaTriangolo(layer),
            "Rettangolo" => CreaQuadrilatero(false, layer),
            "Quadrato" => CreaQuadrilatero(true, layer),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo non supportato.")
        };
    }

    private static Triangolo CreaTriangolo(Layer layer)
    {
        return new Triangolo(
            10,
            "Triangolo",
            Colore.Giallo,
            layer,
            new[]
            {
                CreaPunto(1, 0, double.MaxValue, layer),
                CreaPunto(2, 0, 0, layer),
                CreaPunto(3, double.MaxValue, 0, layer)
            });
    }

    private static FiguraGeometrica CreaQuadrilatero(bool quadrato, Layer layer)
    {
        var vertici = new[]
        {
            CreaPunto(1, 0, 0, layer),
            CreaPunto(2, 0, double.MaxValue, layer),
            CreaPunto(3, double.MaxValue, double.MaxValue, layer),
            CreaPunto(4, double.MaxValue, 0, layer)
        };

        return quadrato
            ? new Quadrato(10, "Quadrato", Colore.Magenta, layer, vertici)
            : new Rettangolo(10, "Rettangolo", Colore.Ciano, layer, vertici);
    }

    private static Punto CreaPunto(int id, double x, double y, Layer layer)
    {
        return new Punto(id, $"Vertice{id}", Colore.Verde, layer, x, y);
    }
}
