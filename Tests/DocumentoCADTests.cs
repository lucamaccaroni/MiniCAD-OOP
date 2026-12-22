using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.Tests;

public class DocumentoCADTests
{
    private static readonly Layer Layer = new("Test");

    private static Punto P(int id, double x = 0, double y = 0) =>
        new(id, $"P{id}", Colore.Nero, Layer, x, y);

    private static DocumentoCAD DocumentoConUnPunto()
    {
        var documento = new DocumentoCAD("Test");
        documento.AggiungiEntita(P(1));
        return documento;
    }

    [Fact]
    public void IdDuplicato_VieneRifiutato()
    {
        var documento = DocumentoConUnPunto();

        Assert.Throws<InvalidOperationException>(() => documento.AggiungiEntita(P(1, 5, 5)));
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void Elimina_RestituisceTrueSoloSeEsiste()
    {
        var documento = DocumentoConUnPunto();

        Assert.True(documento.EliminaEntita(1));
        Assert.False(documento.EliminaEntita(1));
    }

    [Fact]
    public void Cerca_IdInesistente_LanciaEccezione()
    {
        Assert.Throws<KeyNotFoundException>(() => DocumentoConUnPunto().CercaEntita(99));
    }

    [Fact]
    public void Sostituisci_ConCopiaTraslata_NonModificaLOriginale()
    {
        var documento = DocumentoConUnPunto();
        var originale = (Punto)documento.CercaEntita(1);

        documento.SostituisciEntita(1, originale.CopiaTraslata(2, 3));

        var nuovo = (Punto)documento.CercaEntita(1);
        Assert.Equal((2d, 3d), (nuovo.X, nuovo.Y));
        Assert.Equal((0d, 0d), (originale.X, originale.Y));
    }

    [Fact]
    public void Sostituisci_ConIdDiverso_VieneRifiutato()
    {
        Assert.Throws<ArgumentException>(() => DocumentoConUnPunto().SostituisciEntita(1, P(2)));
    }

    [Fact]
    public void Layer_SenzaNome_VieneRifiutato()
    {
        Assert.Throws<ArgumentException>(() => new Layer("   "));
    }

    [Fact]
public void EntitaVisibili_EscludeILayerDisattivati()
{
    var nascosto = new Layer("Nascosto");
    var documento = DocumentoConUnPunto();
    documento.AggiungiEntita(new Punto(2, "P2", Colore.Nero, nascosto, 1, 1));

    nascosto.Disattiva();

    Assert.Equal(1, Assert.Single(documento.EntitaVisibili).Id);
    Assert.Equal(2, documento.ContaEntita());
}

}