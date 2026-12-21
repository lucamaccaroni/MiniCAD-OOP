using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Tests;

public class TriangoloTests
{
    private static readonly Layer Layer = new("Test");

    private static Punto P(int id, double x, double y) =>
        new(id, $"P{id}", Colore.Nero, Layer, x, y);

    [Fact]
    public void TriangoloRettangolo_CalcolaAreaEPerimetro()
    {
        var t = new Triangolo(1, "T", Colore.Nero, Layer,
            new[] { P(2, 0, 0), P(3, 4, 0), P(4, 0, 3) });

        Assert.Equal(6, t.Area(), precision: 10);
        Assert.Equal(12, t.Perimetro(), precision: 10);
    }

    [Fact]
    public void VerticiAllineati_LanciaEccezione()
    {
        Assert.Throws<ArgumentException>(() =>
            new Triangolo(1, "T", Colore.Nero, Layer,
                new[] { P(2, 0, 0), P(3, 1, 1), P(4, 2, 2) }));
    }
}
