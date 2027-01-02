using System.Reflection;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.Core.Tests;

public sealed class EditorSnapshotTests
{
    [Fact]
    public void Snapshot_ConverteTuttiITipiGeometriciInCoordinateMondo()
    {
        var layer = new Layer("Disegno");
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        documento.AggiungiEntita(new Punto(1, "P", Colore.Blu, layer, 1.25, -2.5));
        documento.AggiungiEntita(new Linea(2, "L", Colore.Rosso, layer,
            new Punto(20, "A", Colore.Rosso, layer, 1, 2),
            new Punto(21, "B", Colore.Rosso, layer, 3, 4)));
        documento.AggiungiEntita(new Triangolo(3, "T", Colore.Giallo, layer, new[]
        {
            new Punto(30, "T1", Colore.Giallo, layer, 0, 0),
            new Punto(31, "T2", Colore.Giallo, layer, 4, 0),
            new Punto(32, "T3", Colore.Giallo, layer, 0, 3)
        }));
        documento.AggiungiEntita(new Rettangolo(4, "R", Colore.Ciano, layer, new[]
        {
            new Punto(40, "R1", Colore.Ciano, layer, 0, 0),
            new Punto(41, "R2", Colore.Ciano, layer, 4, 0),
            new Punto(42, "R3", Colore.Ciano, layer, 4, 2),
            new Punto(43, "R4", Colore.Ciano, layer, 0, 2)
        }));
        documento.AggiungiEntita(new Quadrato(5, "Q", Colore.Magenta, layer, new[]
        {
            new Punto(50, "Q1", Colore.Magenta, layer, 0, 0),
            new Punto(51, "Q2", Colore.Magenta, layer, 2, 0),
            new Punto(52, "Q3", Colore.Magenta, layer, 2, 2),
            new Punto(53, "Q4", Colore.Magenta, layer, 0, 2)
        }));

        var entita = controller.GetSnapshot().EntitaVisibili;
        Assert.Equal(new[]
            {
                TipoEntita.Punto,
                TipoEntita.Linea,
                TipoEntita.Triangolo,
                TipoEntita.Rettangolo,
                TipoEntita.Quadrato
            },
            entita.Select(e => e.Tipo));
        Assert.Equal(new[] { 1, 2, 3, 4, 4 }, entita.Select(e => e.Vertici.Count));
        Assert.Equal(new Coordinate2D(1.25, -2.5), entita[0].Vertici[0]);
        Assert.Equal(new[] { new Coordinate2D(1, 2), new Coordinate2D(3, 4) }, entita[1].Vertici);
        Assert.Equal(new Coordinate2D(0, 3), entita[2].Vertici[2]);
        Assert.Equal(new Coordinate2D(0, 2), entita[3].Vertici[3]);
        Assert.Equal(new Coordinate2D(0, 2), entita[4].Vertici[3]);
        Assert.Equal(new double?[] { null, null, 6, 8, 4 }, entita.Select(e => e.Area));
        Assert.Equal(new double?[] { null, null, 12, 12, 8 }, entita.Select(e => e.Perimetro));
        Assert.Equal(new double?[] { null, Math.Sqrt(8), null, null, null }, entita.Select(e => e.Lunghezza));
    }

    [Fact]
    public void Snapshot_RiportaPaletteLayerVisibilitaLayerCorrenteESelezione()
    {
        var layer = new Layer("Visibile", Colore.Giallo);
        var nascosto = new Layer("Nascosto", Colore.Ciano);
        nascosto.Disattiva();
        var documento = new DocumentoCAD("Test");
        var visibile = new Punto(1, "P", Colore.Blu, layer, 2, 3);
        documento.AggiungiEntita(visibile);
        documento.AggiungiEntita(new Punto(2, "N", Colore.Rosso, nascosto, 5, 6));
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(nascosto);
        controller.Seleziona(visibile);

        var snapshot = controller.GetSnapshot();
        Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal(unchecked((int)0xFFFFD700), snapshot.EntitaVisibili[0].ColoreArgb);
        Assert.Equal("Nascosto", snapshot.NomeLayerCorrente);
        Assert.Equal(1, snapshot.IdEntitaSelezionata);
        Assert.Equal(new[] { ("Visibile", true, (int?)unchecked((int)0xFFFFD700)),
            ("Nascosto", false, (int?)unchecked((int)0xFF00FFFF)) },
            snapshot.Layers.Select(l => (l.Nome, l.Visibile, l.ColoreArgb)));
    }

    [Fact]
    public void Snapshot_ECopiaDifensivaNonModificabile()
    {
        var source = new List<Coordinate2D> { new(1, 2) };
        var data = new EntitaViewData(1, "P", TipoEntita.Punto, 0, "L", source);
        source.Add(new Coordinate2D(3, 4));
        var controller = new EditorController(new DocumentoCAD("Vuoto"));
        var snapshot = controller.GetSnapshot();

        Assert.Single(data.Vertici);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<Coordinate2D>)data.Vertici).Add(new Coordinate2D(5, 6)));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<EntitaViewData>)snapshot.EntitaVisibili).Add(data));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<LayerViewData>)snapshot.Layers).Add(new LayerViewData("X", true, null)));
    }

    [Fact]
    public void ContrattoEDto_NonEspongonoTipiModelODiRendering()
    {
        var tipi = new[] { typeof(IEditorController), typeof(Coordinate2D),
            typeof(EntitaViewData), typeof(LayerViewData), typeof(EditorSnapshot) };
        Assert.DoesNotContain(tipi.SelectMany(t => t.GetProperties())
            .Select(p => p.PropertyType), t => t.Namespace == "MiniCAD_OOP.Models"
                || t.Namespace == "System.Drawing" || t.Namespace == "System.Windows.Forms");
        Assert.DoesNotContain(typeof(IEditorController).GetMethods()
            .SelectMany(m => m.GetParameters()).Select(p => p.ParameterType),
            t => t.Namespace == "MiniCAD_OOP.Models"
                || t.Namespace == "System.Drawing" || t.Namespace == "System.Windows.Forms");
        Assert.Equal(typeof(EditorSnapshot), typeof(IEditorController)
            .GetMethod(nameof(IEditorController.GetSnapshot))!.ReturnType);
        Assert.Equal(typeof(int?), typeof(EditorSnapshot)
            .GetProperty(nameof(EditorSnapshot.IdEntitaSelezionata))!.PropertyType);
    }
}
