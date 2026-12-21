using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Tests;

public class RettangoloTests
{
    private static readonly Layer Layer = new("Test");

    private static Punto P(int id, double x, double y) =>
        new(id, $"P{id}", Colore.Nero, Layer, x, y);

    private static Rettangolo Ruotato(double gradi)
    {
        var a = gradi * Math.PI / 180;
        var c = Math.Cos(a);
        var s = Math.Sin(a);
        Punto R(int id, double x, double y) => P(id, x * c - y * s, x * s + y * c);

        return new Rettangolo(1, "R", Colore.Nero, Layer,
            new[] { R(2, 0, 0), R(3, 3.3, 0), R(4, 3.3, 1.7), R(5, 0, 1.7) });
    }

    [Fact]
    public void RettangoloRuotato_CalcolaAreaEPerimetro()
    {
        var r = Ruotato(17);

        Assert.Equal(5.61, r.Area(), precision: 10);
        Assert.Equal(10, r.Perimetro(), precision: 10);
    }

    [Fact]
    public void TraslazioneLontana_ConservaLArea()
    {
        var copia = (Rettangolo)Ruotato(17)
            .CopiaTraslata(100000.1, 100000.0 / 3);

        Assert.Equal(5.61, copia.Area(), precision: 6);
    }

    [Fact]
public void Parallelogramma_QuasiRettangolo_VieneRifiutato()
{
    Assert.Throws<ArgumentException>(() =>
        new Rettangolo(1, "R", Colore.Nero, Layer,
            new[] { P(2, 0, 0), P(3, 4, 0), P(4, 4.001, 2), P(5, 0.001, 2) }));
}
}