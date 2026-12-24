using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class DescrizioniTests
{
    [Fact]
    public void Punto_DescrizioneRestituisceTestoAtteso()
    {
        var punto = CreaPunto(1, "Centro", Colore.Blu, new Layer("Geometria"), 1, 2);

        Assert.Equal(
            "Punto \"Centro\" (ID: 1) alle coordinate (1, 2), colore Blu, layer \"Geometria\".",
            punto.Descrizione());
    }

    [Fact]
    public void Linea_DescrizioneRestituisceTestoAtteso()
    {
        var layer = new Layer("Geometria");
        var linea = new Linea(
            3,
            "L1",
            Colore.Rosso,
            layer,
            CreaPunto(1, "Inizio", Colore.Blu, layer, 0, 0),
            CreaPunto(2, "Fine", Colore.Verde, layer, 3, 4));

        Assert.Equal(
            "Linea \"L1\" (ID: 3) da Inizio a Fine, colore Rosso, layer \"Geometria\".",
            linea.Descrizione());
    }

    [Fact]
    public void Triangolo_DescrizioneRestituisceTestoAtteso()
    {
        var layer = new Layer("Forme");
        var triangolo = new Triangolo(
            10,
            "T",
            Colore.Giallo,
            layer,
            new[]
            {
                CreaPunto(1, "A", Colore.Nero, layer, 0, 0),
                CreaPunto(2, "B", Colore.Nero, layer, 4, 0),
                CreaPunto(3, "C", Colore.Nero, layer, 0, 3)
            });

        Assert.Equal(
            "Triangolo \"T\" (ID: 10) con vertici (0, 0); (4, 0); (0, 3), colore Giallo, layer \"Forme\".",
            triangolo.Descrizione());
    }

    [Fact]
    public void Rettangolo_DescrizioneRestituisceTestoAtteso()
    {
        var layer = new Layer("Forme");
        var rettangolo = new Rettangolo(
            11,
            "R",
            Colore.Ciano,
            layer,
            new[]
            {
                CreaPunto(1, "A", Colore.Nero, layer, 0, 0),
                CreaPunto(2, "B", Colore.Nero, layer, 4, 0),
                CreaPunto(3, "C", Colore.Nero, layer, 4, 2),
                CreaPunto(4, "D", Colore.Nero, layer, 0, 2)
            });

        Assert.Equal(
            "Rettangolo \"R\" (ID: 11) con vertici (0, 0); (4, 0); (4, 2); (0, 2), colore Ciano, layer \"Forme\".",
            rettangolo.Descrizione());
    }

    [Fact]
    public void Quadrato_DescrizioneRestituisceTestoAtteso()
    {
        var layer = new Layer("Forme");
        var quadrato = new Quadrato(
            12,
            "Q",
            Colore.Magenta,
            layer,
            new[]
            {
                CreaPunto(1, "A", Colore.Nero, layer, 0, 0),
                CreaPunto(2, "B", Colore.Nero, layer, 2, 0),
                CreaPunto(3, "C", Colore.Nero, layer, 2, 2),
                CreaPunto(4, "D", Colore.Nero, layer, 0, 2)
            });

        Assert.Equal(
            "Quadrato \"Q\" (ID: 12) con vertici (0, 0); (2, 0); (2, 2); (0, 2), colore Magenta, layer \"Forme\".",
            quadrato.Descrizione());
    }

    private static Punto CreaPunto(
        int id,
        string nome,
        Colore colore,
        Layer layer,
        double x,
        double y)
    {
        return new Punto(id, nome, colore, layer, x, y);
    }
}
