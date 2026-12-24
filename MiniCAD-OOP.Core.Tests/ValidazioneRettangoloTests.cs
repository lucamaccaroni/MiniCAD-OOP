using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class ValidazioneRettangoloTests
{
    [Fact]
    public void Rettangolo_ConAngoliRettiMaLatiOppostiNonParalleli_LanciaArgumentException()
    {
        const double scostamento = 7.5e-13;
        var vertici = new[]
        {
            CreaPunto(1, 0, 0),
            CreaPunto(2, 1, 0),
            CreaPunto(3, 1 - scostamento, 1),
            CreaPunto(4, -scostamento, 1 - 2 * scostamento)
        };

        var errore = Assert.Throws<ArgumentException>(
            () => new Rettangolo(10, "Rettangolo", Colore.Blu, new Layer("Forme"), vertici));

        Assert.Contains("lati opposti", errore.Message);
    }

    private static Punto CreaPunto(int id, double x, double y)
    {
        return new Punto(id, $"Vertice{id}", Colore.Nero, new Layer("Vertici"), x, y);
    }
}
