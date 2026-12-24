using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class PuntoDistanzaOverflowTests
{
    [Fact]
    public void Distanza_ConDifferenzeCoordinateNonFiniteRestituisceInfinitoPositivo()
    {
        var primo = new Punto(
            1,
            "Primo",
            Colore.Blu,
            new Layer("Principale"),
            double.MaxValue,
            0);
        var secondo = new Punto(
            2,
            "Secondo",
            Colore.Rosso,
            new Layer("Principale"),
            -double.MaxValue,
            0);

        Assert.Equal(double.PositiveInfinity, primo.Distanza(secondo));
    }
}
