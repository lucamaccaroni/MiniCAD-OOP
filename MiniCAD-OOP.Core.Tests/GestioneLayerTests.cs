using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.Core.Tests;

public class GestioneLayerTests
{
    private static Punto CreaPunto(Layer layer) => new(1, "P", Colore.Verde, layer, 0, 0);

    [Fact]
    public void CreaLayer_ConNomeDuplicato_VieneRifiutato()
    {
        var documento = new DocumentoCAD("Test");
        documento.CreaLayer("Quote");

        Assert.Throws<InvalidOperationException>(() => documento.CreaLayer(" quote "));
        Assert.Single(documento.Layers);
    }

    [Fact]
    public void ColoreDelLayer_PrevaleSuQuelloDellEntita()
    {
        var punto = CreaPunto(new Layer("A"));
        Assert.Equal(Colore.Verde, punto.ColoreVisualizzato);

        punto.Layer.CambiaColore(Colore.Rosso);

        Assert.Equal(Colore.Rosso, punto.ColoreVisualizzato);
    }

    [Fact]
    public void AssegnaLayer_SuLayerSpento_NascondeSoloQuellEntita()
    {
        var documento = new DocumentoCAD("Test");
        var punto = CreaPunto(new Layer("A"));
        documento.AggiungiEntita(punto);
        var spento = documento.CreaLayer("B");
        spento.Disattiva();

        punto.AssegnaLayer(spento);

        Assert.Empty(documento.EntitaVisibili);
    }

    [Fact]
    public void RettangoloRuotato_TraslatoLontano_RestaValido()
    {
        var c = Math.Cos(17 * Math.PI / 180);
        var s = Math.Sin(17 * Math.PI / 180);
        var layer = new Layer("A");
        Punto P(int id, double x, double y) =>
            new(id, $"P{id}", Colore.Nero, layer, x * c - y * s, x * s + y * c);
        var rettangolo = new Rettangolo(1, "R", Colore.Nero, layer,
            new[] { P(2, 0, 0), P(3, 3.3, 0), P(4, 3.3, 1.7), P(5, 0, 1.7) });

        var copia = (Rettangolo)rettangolo.CopiaTraslata(100000.1, 100000.0 / 3);

        Assert.Equal(5.61, copia.Area(), precision: 6);
    }
}
