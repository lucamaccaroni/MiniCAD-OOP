using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.Core.Tests;

[Collection("Console")]
public class DocumentoCADStampaTests
{
    [Fact]
    public void StampaElenco_StampaDescrizioniNoteNellOrdineDiInserimento()
    {
        var documento = new DocumentoCAD("Disegno");
        var layer = new Layer("Stampa");
        documento.AggiungiEntita(new Punto(1, "Primo", Colore.Blu, layer, 2, 3));
        documento.AggiungiEntita(new Linea(
            2,
            "Segmento",
            Colore.Rosso,
            layer,
            new Punto(3, "Inizio", Colore.Verde, layer, 0, 0),
            new Punto(4, "Fine", Colore.Giallo, layer, 3, 4)));

        var output = CatturaOutput(documento.StampaElenco);

        Assert.Equal(
            "Punto \"Primo\" (ID: 1) alle coordinate (2, 3), colore Blu, layer \"Stampa\"."
            + Environment.NewLine
            + "Linea \"Segmento\" (ID: 2) da Inizio a Fine, colore Rosso, layer \"Stampa\"."
            + Environment.NewLine,
            output);
    }

    [Fact]
    public void StampaElenco_ConDocumentoVuotoNonScriveOutput()
    {
        var documento = new DocumentoCAD("Vuoto");

        var output = CatturaOutput(documento.StampaElenco);

        Assert.Equal(string.Empty, output);
    }

    private static string CatturaOutput(Action azione)
    {
        using var output = new StringWriter();
        var outputPrecedente = Console.Out;

        try
        {
            Console.SetOut(output);
            azione();
            return output.ToString();
        }
        finally
        {
            Console.SetOut(outputPrecedente);
        }
    }
}
