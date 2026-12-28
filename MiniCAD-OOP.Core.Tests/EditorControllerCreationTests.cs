using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.Core.Tests;

public sealed class EditorControllerCreationTests
{
    private readonly DocumentoCAD documento;
    private readonly Layer layer;
    private readonly EditorController controller;

    public EditorControllerCreationTests()
    {
        documento = new DocumentoCAD("Test");
        layer = documento.CreaLayer("Principale");
        controller = new EditorController(documento);
    }

    [Fact]
    public void CreaPunto_CreaEntitaConCoordinatePrecisioneEColoriePredefiniti()
    {
        var posizione = new Coordinate2D(Math.PI, -double.Epsilon);

        Assert.True(controller.CreaPunto(posizione));

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal(0, punto.Id);
        Assert.Equal("Punto 0", punto.Nome);
        Assert.Equal(Colore.Blu, punto.Colore);
        Assert.Same(layer, punto.Layer);
        Assert.Equal(posizione.X, punto.X);
        Assert.Equal(posizione.Y, punto.Y);

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((0, "Punto 0", TipoEntita.Punto), (dato.Id, dato.Nome, dato.Tipo));
        Assert.Equal(new[] { posizione }, dato.Vertici);
    }

    [Fact]
    public void CreaLinea_CreaEstremiEPreservaOrdineCoordinateEConvenzioniId()
    {
        var inizio = new Coordinate2D(-1.25, 2.5);
        var fine = new Coordinate2D(3.75, -4.125);

        Assert.True(controller.CreaLinea(inizio, fine));

        var linea = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Equal(2, linea.Id);
        Assert.Equal("Linea 2", linea.Nome);
        Assert.Equal(Colore.Blu, linea.Colore);
        Assert.Same(layer, linea.Layer);
        Assert.Equal((0, "Estremo linea 0"), (linea.Inizio.Id, linea.Inizio.Nome));
        Assert.Equal((1, "Estremo linea 1"), (linea.Fine.Id, linea.Fine.Nome));
        Assert.Same(layer, linea.Inizio.Layer);
        Assert.Same(layer, linea.Fine.Layer);
        Assert.Equal(new[] { inizio, fine }, new[]
        {
            new Coordinate2D(linea.Inizio.X, linea.Inizio.Y),
            new Coordinate2D(linea.Fine.X, linea.Fine.Y)
        });

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((TipoEntita.Linea, 2), (dato.Tipo, dato.Id));
        Assert.Equal(new[] { inizio, fine }, dato.Vertici);
    }

    [Fact]
    public void CreaTriangolo_PreservaOrdineVerticiEConvenzioniId()
    {
        var vertici = new[]
        {
            new Coordinate2D(3, 0),
            new Coordinate2D(0, 0),
            new Coordinate2D(0, 4)
        };

        Assert.True(controller.CreaTriangolo(vertici));

        var triangolo = Assert.IsType<Triangolo>(Assert.Single(documento.Entita));
        Assert.Equal(3, triangolo.Id);
        Assert.Equal("Triangolo 3", triangolo.Nome);
        Assert.Equal(Colore.Blu, triangolo.Colore);
        Assert.Same(layer, triangolo.Layer);
        Assert.Equal(new[] { 0, 1, 2 }, triangolo.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(new[] { "Vertice triangolo 0", "Vertice triangolo 1", "Vertice triangolo 2" },
            triangolo.Vertici.Select(vertice => vertice.Nome));
        Assert.All(triangolo.Vertici, vertice => Assert.Same(layer, vertice.Layer));
        Assert.Equal(vertici, triangolo.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((TipoEntita.Triangolo, 3), (dato.Tipo, dato.Id));
        Assert.Equal(vertici, dato.Vertici);
    }

    [Fact]
    public void CreaRettangolo_PreservaOrdineVerticiEConvenzioniId()
    {
        var vertici = new[]
        {
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 2)
        };

        Assert.True(controller.CreaRettangolo(vertici));

        var rettangolo = Assert.IsType<Rettangolo>(Assert.Single(documento.Entita));
        Assert.Equal(4, rettangolo.Id);
        Assert.Equal("Rettangolo 4", rettangolo.Nome);
        Assert.Equal(Colore.Blu, rettangolo.Colore);
        Assert.Same(layer, rettangolo.Layer);
        Assert.Equal(new[] { 0, 1, 2, 3 }, rettangolo.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(new[] { "Vertice rettangolo 0", "Vertice rettangolo 1", "Vertice rettangolo 2", "Vertice rettangolo 3" },
            rettangolo.Vertici.Select(vertice => vertice.Nome));
        Assert.All(rettangolo.Vertici, vertice => Assert.Same(layer, vertice.Layer));
        Assert.Equal(vertici, rettangolo.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((TipoEntita.Rettangolo, 4), (dato.Tipo, dato.Id));
        Assert.Equal(vertici, dato.Vertici);
    }

    [Fact]
    public void CreaQuadrato_PreservaOrdineVerticiEConvenzioniId()
    {
        var vertici = new[]
        {
            new Coordinate2D(2, 2),
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0)
        };

        Assert.True(controller.CreaQuadrato(vertici));

        var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
        Assert.Equal(4, quadrato.Id);
        Assert.Equal(4, quadrato.Vertici.Count);
        Assert.Equal("Quadrato 4", quadrato.Nome);
        Assert.Equal(Colore.Blu, quadrato.Colore);
        Assert.Same(layer, quadrato.Layer);
        Assert.Equal(new[] { 0, 1, 2, 3 }, quadrato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(new[] { "Vertice quadrato 0", "Vertice quadrato 1", "Vertice quadrato 2", "Vertice quadrato 3" },
            quadrato.Vertici.Select(vertice => vertice.Nome));
        Assert.All(quadrato.Vertici, vertice => Assert.Same(layer, vertice.Layer));
        Assert.Equal(vertici, quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((TipoEntita.Quadrato, 4), (dato.Tipo, dato.Id));
        Assert.Equal(vertici, dato.Vertici);
    }

    [Fact]
    public void Creazioni_AssegnanoIdUnivociCompatibiliConLaNumerazioneEsistente()
    {
        var documentoConEntita = new DocumentoCAD("Test");
        var layerTest = documentoConEntita.CreaLayer("Principale");
        documentoConEntita.AggiungiEntita(new Punto(1, "Esistente", Colore.Verde, layerTest, 0, 0));
        var controllerTest = new EditorController(documentoConEntita);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(1, 1)));
        Assert.True(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(2, 2)));

        var id = documentoConEntita.Entita
            .SelectMany(entita => entita switch
            {
                Linea linea => new[] { linea.Id, linea.Inizio.Id, linea.Fine.Id },
                _ => new[] { entita.Id }
            })
            .ToArray();
        Assert.Equal(new[] { 1, 0, 4, 2, 3 }, id);
        Assert.Equal(id.Length, id.Distinct().Count());
    }

    [Fact]
    public void Creazione_AssegnaLayerCorrenteEColorePredefinito()
    {
        var secondo = documento.CreaLayer("Secondo");
        controller.ImpostaLayerCorrente(secondo);

        Assert.True(controller.CreaPunto(new Coordinate2D(1, 1)));

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Same(secondo, punto.Layer);
        Assert.Equal(Colore.Blu, punto.Colore);
        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal(secondo.Nome, dato.NomeLayer);
        Assert.Equal(unchecked((int)0xFF0000FF), dato.ColoreArgb);
    }

    [Fact]
    public void Creazioni_ConInputNonValidi_OListeNull_RestituisconoFalseSenzaModificareStato()
    {
        var (documentoTest, controllerTest, esistente, corrente, prima) = CreaScenario();
        var verticiConNaN = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(1, 0),
            new Coordinate2D(0, double.NaN)
        };
        var verticiConInfinito = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 2),
            new Coordinate2D(0, double.PositiveInfinity)
        };
        var verticiConNullo = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0),
            new Coordinate2D(2, 2),
            null!
        };

        Assert.False(controllerTest.CreaPunto(new Coordinate2D(double.NaN, 0)));
        Assert.False(controllerTest.CreaPunto(new Coordinate2D(0, double.PositiveInfinity)));
        Assert.False(controllerTest.CreaPunto(new Coordinate2D(double.NegativeInfinity, 0)));
        Assert.False(controllerTest.CreaLinea(null!, new Coordinate2D(0, 0)));
        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, 0), null!));
        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, double.NaN), new Coordinate2D(1, 1)));
        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, double.NegativeInfinity)));
        Assert.False(controllerTest.CreaTriangolo(null!));
        Assert.False(controllerTest.CreaRettangolo(null!));
        Assert.False(controllerTest.CreaQuadrato(null!));
        Assert.False(controllerTest.CreaTriangolo(verticiConNaN));
        Assert.False(controllerTest.CreaRettangolo(verticiConInfinito));
        Assert.False(controllerTest.CreaQuadrato(verticiConNullo));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(0, 0)));
        var nuova = Assert.IsType<Punto>(documentoTest.Entita[^1]);
        Assert.Equal(0, nuova.Id);
    }

    [Fact]
    public void Creazioni_ConNumeroVerticiErrato_RestituisconoFalseSenzaModificareStato()
    {
        var (documentoTest, controllerTest, esistente, corrente, prima) = CreaScenario();
        var dueVertici = new[] { new Coordinate2D(0, 0), new Coordinate2D(1, 0) };
        var treVertici = new[] { new Coordinate2D(0, 0), new Coordinate2D(1, 0), new Coordinate2D(0, 1) };
        var quattroVertici = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 3),
            new Coordinate2D(0, 3)
        };
        var cinqueVertici = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(1, 0),
            new Coordinate2D(2, 1),
            new Coordinate2D(1, 2),
            new Coordinate2D(0, 2)
        };

        Assert.False(controllerTest.CreaTriangolo(Array.Empty<Coordinate2D>()));
        Assert.False(controllerTest.CreaTriangolo(dueVertici));
        Assert.False(controllerTest.CreaTriangolo(quattroVertici));
        Assert.False(controllerTest.CreaRettangolo(treVertici));
        Assert.False(controllerTest.CreaRettangolo(cinqueVertici));
        Assert.False(controllerTest.CreaQuadrato(treVertici));
        Assert.False(controllerTest.CreaQuadrato(cinqueVertici));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
    }

    [Fact]
    public void Creazioni_ConGeometrieRifiutateDalModel_RestituisconoFalseSenzaConsumareIdOModificareStato()
    {
        var (documentoTest, controllerTest, esistente, corrente, prima) = CreaScenario();
        var triangoloAllineato = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 2),
            new Coordinate2D(4, 4)
        };
        var triangoloConVerticiCoincidenti = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(0, 0),
            new Coordinate2D(1, 1)
        };
        var rettangoloNonRettangolo = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(5, 2),
            new Coordinate2D(1, 2)
        };
        var quadratoConLatiDiversi = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 2),
            new Coordinate2D(0, 2)
        };

        Assert.False(controllerTest.CreaTriangolo(triangoloAllineato));
        Assert.False(controllerTest.CreaTriangolo(triangoloConVerticiCoincidenti));
        Assert.False(controllerTest.CreaRettangolo(rettangoloNonRettangolo));
        Assert.False(controllerTest.CreaQuadrato(quadratoConLatiDiversi));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(0, 0)));
        var nuova = Assert.IsType<Punto>(documentoTest.Entita[^1]);
        Assert.Equal(0, nuova.Id);
    }

    [Fact]
    public void CreaPunto_ConIdEsternoZeroAggiuntoDopoIlController_GeneraIdDiversoEConservaEntrambeLeEntita()
    {
        var documentoTest = new DocumentoCAD("Test");
        var controllerTest = new EditorController(documentoTest);
        var layer = documentoTest.CreaLayer("Principale");
        var esterna = new Punto(0, "Esterna", Colore.Verde, layer, 1.5, -2.5);
        documentoTest.AggiungiEntita(esterna);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2.5, 3.5)));

        Assert.Equal(2, documentoTest.ContaEntita());
        Assert.Same(esterna, documentoTest.Entita[0]);
        var nuova = Assert.IsType<Punto>(documentoTest.Entita[1]);
        Assert.Equal(1, nuova.Id);
        Assert.NotEqual(esterna.Id, nuova.Id);
        Assert.Equal(new[] { 0, 1 }, IdUtilizzati(documentoTest));
        Assert.Equal(
            new[] { 0, 1 },
            controllerTest.GetSnapshot().EntitaVisibili.Select(dato => dato.Id).OrderBy(id => id));
    }

    [Fact]
    public void Creazioni_DopoIdEsternoSuperioreAlProssimoId_UsanoIdLiberiEUnivoci()
    {
        var documentoTest = new DocumentoCAD("Test");
        var layer = documentoTest.CreaLayer("Principale");
        var controllerTest = new EditorController(documentoTest);
        var esterna = new Punto(100, "Esterna", Colore.Verde, layer, 0, 0);
        documentoTest.AggiungiEntita(esterna);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(1, 1)));
        Assert.True(controllerTest.CreaLinea(new Coordinate2D(2, 2), new Coordinate2D(3, 3)));
        Assert.True(controllerTest.CreaPunto(new Coordinate2D(4, 4)));

        Assert.Equal(0, Assert.IsType<Punto>(documentoTest.Entita[1]).Id);
        var linea = Assert.IsType<Linea>(documentoTest.Entita[2]);
        Assert.Equal((1, 2, 3), (linea.Inizio.Id, linea.Fine.Id, linea.Id));
        Assert.Equal(4, Assert.IsType<Punto>(documentoTest.Entita[3]).Id);
        Assert.Same(esterna, documentoTest.Entita[0]);
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 100 }, IdUtilizzati(documentoTest));
        Assert.Equal(4, controllerTest.GetSnapshot().EntitaVisibili.Count);
    }

    [Fact]
    public void Creazioni_SincronizzanoIdEsterniDiEstremiEVertici()
    {
        var documentoTest = new DocumentoCAD("Test");
        var layer = documentoTest.CreaLayer("Principale");
        var controllerTest = new EditorController(documentoTest);
        var lineaEsterna = new Linea(
            2,
            "Linea esterna",
            Colore.Rosso,
            layer,
            new Punto(0, "Estremo esterno 0", Colore.Blu, layer, 0, 0),
            new Punto(1, "Estremo esterno 1", Colore.Blu, layer, 1, 0));
        var triangoloEsterno = new Triangolo(
            6,
            "Triangolo esterno",
            Colore.Verde,
            layer,
            new[]
            {
                new Punto(3, "Vertice esterno 0", Colore.Blu, layer, 0, 0),
                new Punto(4, "Vertice esterno 1", Colore.Blu, layer, 4, 0),
                new Punto(5, "Vertice esterno 2", Colore.Blu, layer, 0, 3)
            });
        documentoTest.AggiungiEntita(lineaEsterna);
        documentoTest.AggiungiEntita(triangoloEsterno);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2, 2)));
        Assert.True(controllerTest.CreaTriangolo(new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0),
            new Coordinate2D(0, 2)
        }));

        Assert.Equal(7, Assert.IsType<Punto>(documentoTest.Entita[2]).Id);
        var nuovoTriangolo = Assert.IsType<Triangolo>(documentoTest.Entita[3]);
        Assert.Equal(11, nuovoTriangolo.Id);
        Assert.Equal(new[] { 8, 9, 10 }, nuovoTriangolo.Vertici.Select(vertice => vertice.Id));
        Assert.Same(lineaEsterna, documentoTest.Entita[0]);
        Assert.Same(triangoloEsterno, documentoTest.Entita[1]);
        Assert.Equal(Enumerable.Range(0, 12), IdUtilizzati(documentoTest));
        Assert.Equal(4, controllerTest.GetSnapshot().EntitaVisibili.Count);
    }

    [Fact]
    public void Creazioni_SincronizzanoPiuEntitaEsterneAggiunteDirettamenteAlDocumento()
    {
        var documentoTest = new DocumentoCAD("Test");
        var layer = documentoTest.CreaLayer("Principale");
        var controllerTest = new EditorController(documentoTest);
        var puntoEsterno = new Punto(0, "Punto esterno", Colore.Verde, layer, 0, 0);
        var inizioEsterno = new Punto(1, "Estremo esterno 0", Colore.Blu, layer, 1, 0);
        var fineEsterno = new Punto(2, "Estremo esterno 1", Colore.Blu, layer, 1, 1);
        var lineaEsterna = new Linea(3, "Linea esterna", Colore.Rosso, layer, inizioEsterno, fineEsterno);
        var rettangoloEsterno = new Rettangolo(
            8,
            "Rettangolo esterno",
            Colore.Magenta,
            layer,
            new[]
            {
                new Punto(4, "Vertice esterno 0", Colore.Blu, layer, 0, 2),
                new Punto(5, "Vertice esterno 1", Colore.Blu, layer, 0, 0),
                new Punto(6, "Vertice esterno 2", Colore.Blu, layer, 4, 0),
                new Punto(7, "Vertice esterno 3", Colore.Blu, layer, 4, 2)
            });
        documentoTest.AggiungiEntita(puntoEsterno);
        documentoTest.AggiungiEntita(lineaEsterna);
        documentoTest.AggiungiEntita(rettangoloEsterno);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(5, 5)));
        Assert.True(controllerTest.CreaLinea(new Coordinate2D(6, 6), new Coordinate2D(7, 7)));
        Assert.True(controllerTest.CreaQuadrato(new[]
        {
            new Coordinate2D(2, 2),
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0)
        }));

        Assert.Equal(6, documentoTest.ContaEntita());
        Assert.Same(puntoEsterno, documentoTest.Entita[0]);
        Assert.Same(lineaEsterna, documentoTest.Entita[1]);
        Assert.Same(rettangoloEsterno, documentoTest.Entita[2]);
        Assert.Equal(9, Assert.IsType<Punto>(documentoTest.Entita[3]).Id);
        var nuovaLinea = Assert.IsType<Linea>(documentoTest.Entita[4]);
        Assert.Equal((10, 11, 12), (nuovaLinea.Inizio.Id, nuovaLinea.Fine.Id, nuovaLinea.Id));
        var nuovoQuadrato = Assert.IsType<Quadrato>(documentoTest.Entita[5]);
        Assert.Equal(17, nuovoQuadrato.Id);
        Assert.Equal(new[] { 13, 14, 15, 16 }, nuovoQuadrato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(Enumerable.Range(0, 18), IdUtilizzati(documentoTest));
        Assert.Equal(
            new[] { 0, 3, 8, 9, 12, 17 },
            controllerTest.GetSnapshot().EntitaVisibili.Select(dato => dato.Id).OrderBy(id => id));
    }

    [Fact]
    public void Creazioni_DopoFallimentoConIdEsternoSincronizzato_NonConsumanoIdEPreservanoStato()
    {
        var documentoTest = new DocumentoCAD("Test");
        var layer = documentoTest.CreaLayer("Principale");
        var corrente = documentoTest.CreaLayer("Corrente");
        var controllerTest = new EditorController(documentoTest);
        var esterna = new Punto(0, "Esterna", Colore.Verde, layer, 5, 5);
        documentoTest.AggiungiEntita(esterna);
        controllerTest.ImpostaLayerCorrente(corrente);
        controllerTest.Seleziona(esterna);
        var prima = controllerTest.GetSnapshot();
        var triangoloAllineato = new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 2),
            new Coordinate2D(4, 4)
        };

        Assert.False(controllerTest.CreaTriangolo(triangoloAllineato));
        Assert.False(controllerTest.CreaPunto(new Coordinate2D(double.NaN, 0)));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esterna, Assert.Single(documentoTest.Entita));
        Assert.Same(esterna, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Equal(new[] { 0 }, IdUtilizzati(documentoTest));

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2, 2)));
        Assert.True(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 1)));

        var nuovoPunto = Assert.IsType<Punto>(documentoTest.Entita[1]);
        Assert.Equal(1, nuovoPunto.Id);
        var nuovaLinea = Assert.IsType<Linea>(documentoTest.Entita[2]);
        Assert.Equal((2, 3, 4), (nuovaLinea.Inizio.Id, nuovaLinea.Fine.Id, nuovaLinea.Id));
        Assert.Same(esterna, documentoTest.Entita[0]);
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, IdUtilizzati(documentoTest));
        Assert.Equal(3, documentoTest.ContaEntita());
        Assert.Same(esterna, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        Assert.Equal(3, controllerTest.GetSnapshot().EntitaVisibili.Count);
    }

    [Fact]
    public void CreaLinea_ConIdEsauriti_RestituisceFalseESenzaModificareStato()
    {
        var (documentoTest, controllerTest, esistente, esterno, corrente, prima) = CreaScenarioEsaurimentoId();

        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 1)));

        Assert.Equal(2, documentoTest.ContaEntita());
        Assert.Same(esistente, documentoTest.Entita[0]);
        Assert.Same(esterno, documentoTest.Entita[1]);
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Equal(new[] { 10, int.MaxValue }, IdUtilizzati(documentoTest));

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2, 2)));
        Assert.Equal(int.MaxValue - 2, Assert.IsType<Punto>(documentoTest.Entita[^1]).Id);
    }

    [Fact]
    public void Creazioni_DopoFallimentoPerIdEsauriti_RiutilizzanoGliIdLiberati()
    {
        var (documentoTest, controllerTest, esistente, esterno, corrente, _) = CreaScenarioEsaurimentoId();

        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 1)));
        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2, 2)));
        Assert.True(controllerTest.CreaPunto(new Coordinate2D(3, 3)));

        var primo = Assert.IsType<Punto>(documentoTest.Entita[2]);
        var secondo = Assert.IsType<Punto>(documentoTest.Entita[3]);
        Assert.Equal(int.MaxValue - 2, primo.Id);
        Assert.Equal(int.MaxValue - 1, secondo.Id);
        Assert.Same(esistente, documentoTest.Entita[0]);
        Assert.Same(esterno, documentoTest.Entita[1]);
        Assert.Equal(
            new[] { 10, int.MaxValue - 2, int.MaxValue - 1, int.MaxValue },
            IdUtilizzati(documentoTest));

        var dopoSuccessi = controllerTest.GetSnapshot();
        Assert.False(controllerTest.CreaPunto(new Coordinate2D(4, 4)));
        Assert.Equal(4, documentoTest.ContaEntita());
        AssertSnapshotUguale(dopoSuccessi, controllerTest.GetSnapshot());
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
    }

    [Fact]
    public void Creazioni_ConIdEsauriti_PreservanoIdPreesistentiEdEsterni()
    {
        var (documentoTest, controllerTest, esistente, esterno, corrente, prima) = CreaScenarioEsaurimentoId();

        Assert.False(controllerTest.CreaTriangolo(new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0),
            new Coordinate2D(0, 2)
        }));

        Assert.Equal(2, documentoTest.ContaEntita());
        Assert.Same(esistente, documentoTest.Entita[0]);
        Assert.Same(esterno, documentoTest.Entita[1]);
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Equal(new[] { 10, int.MaxValue }, IdUtilizzati(documentoTest));

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(2, 2)));
        Assert.Equal(int.MaxValue - 2, Assert.IsType<Punto>(documentoTest.Entita[^1]).Id);
    }

    [Fact]
    public void Creazioni_ConIdDisponibili_DopoCorrezione_PuntoTriangoloRettangoloEQuadratoRestanoFunzionanti()
    {
        var documentoTest = new DocumentoCAD("Test");
        documentoTest.CreaLayer("Principale");
        var controllerTest = new EditorController(documentoTest);

        Assert.True(controllerTest.CreaPunto(new Coordinate2D(0, 0)));
        Assert.True(controllerTest.CreaTriangolo(new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0),
            new Coordinate2D(0, 2)
        }));
        Assert.True(controllerTest.CreaRettangolo(new[]
        {
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 2)
        }));
        Assert.True(controllerTest.CreaQuadrato(new[]
        {
            new Coordinate2D(2, 2),
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0)
        }));

        Assert.Equal(
            new[] { "Punto", "Triangolo", "Rettangolo", "Quadrato" },
            documentoTest.Entita.Select(entita => entita.GetType().Name));
        Assert.Equal(Enumerable.Range(0, 15), IdUtilizzati(documentoTest));
        Assert.Equal(4, controllerTest.GetSnapshot().EntitaVisibili.Count);
    }

    [Fact]
    public void IEditorController_EsponeLeCinqueCreazioniSenzaTipiModelODiRendering()
    {
        var metodi = typeof(IEditorController).GetMethods();
        var attesi = new (string Nome, Type[] Parametri)[]
        {
            ("CreaPunto", new[] { typeof(Coordinate2D) }),
            ("CreaLinea", new[] { typeof(Coordinate2D), typeof(Coordinate2D) }),
            ("CreaTriangolo", new[] { typeof(IReadOnlyList<Coordinate2D>) }),
            ("CreaRettangolo", new[] { typeof(IReadOnlyList<Coordinate2D>) }),
            ("CreaQuadrato", new[] { typeof(IReadOnlyList<Coordinate2D>) })
        };

        foreach (var (nome, parametri) in attesi)
        {
            var metodo = metodi.Single(metodo => metodo.Name == nome);
            Assert.Equal(typeof(bool), metodo.ReturnType);
            Assert.Equal(parametri, metodo.GetParameters().Select(parametro => parametro.ParameterType));
            foreach (var tipo in metodo.GetParameters().Select(parametro => parametro.ParameterType).Append(metodo.ReturnType))
            {
                Assert.NotEqual("MiniCAD_OOP.Models", tipo.Namespace);
                Assert.NotEqual("System.Drawing", tipo.Namespace);
                Assert.NotEqual("System.Windows.Forms", tipo.Namespace);
            }
        }
    }

    [Fact]
    public void Creazioni_ConLayerCorrenteNascosto_RestituisconoFalseSenzaAggiungereEntitaOConsumareId()
    {
        var (documentoTest, controllerTest, esistente, corrente, _) = CreaScenario();
        Assert.True(controllerTest.ImpostaVisibilitaLayer(corrente.Nome, false));
        var prima = controllerTest.GetSnapshot();
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        var modifiche = 0;
        controllerTest.Messaggio += messaggi.Add;
        controllerTest.StatoCambiato += snapshots.Add;
        controllerTest.Modificato += () => modifiche++;

        Assert.False(controllerTest.CreaPunto(new Coordinate2D(0, 0)));
        Assert.False(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 0)));
        Assert.False(controllerTest.CreaTriangolo(new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0),
            new Coordinate2D(0, 2)
        }));
        Assert.False(controllerTest.CreaRettangolo(new[]
        {
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(4, 2)
        }));
        Assert.False(controllerTest.CreaQuadrato(new[]
        {
            new Coordinate2D(2, 2),
            new Coordinate2D(0, 2),
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 0)
        }));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esistente, Assert.Single(documentoTest.Entita));
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Empty(snapshots);
        Assert.Equal(0, modifiche);
        Assert.Equal(5, messaggi.Count);
        Assert.All(messaggi, messaggio => Assert.Equal(
            "Impossibile creare entità: il layer di destinazione è nascosto.",
            messaggio));

        Assert.True(controllerTest.ImpostaVisibilitaLayer(corrente.Nome, true));
        Assert.True(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 0)));
        var linea = Assert.IsType<Linea>(documentoTest.Entita[^1]);
        Assert.Equal((0, 1, 2), (linea.Inizio.Id, linea.Fine.Id, linea.Id));
    }

    [Fact]
    public void Creazioni_ConPrimoLayerNascostoENessunaCorrenteEsplicita_NonCreanoLayer()
    {
        var documentoTest = new DocumentoCAD("Test");
        var nascosto = documentoTest.CreaLayer("Nascosto");
        var controllerTest = new EditorController(documentoTest);
        Assert.True(controllerTest.ImpostaVisibilitaLayer("Nascosto", false));
        var prima = controllerTest.GetSnapshot();
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        var modifiche = 0;
        controllerTest.Messaggio += messaggi.Add;
        controllerTest.StatoCambiato += snapshots.Add;
        controllerTest.Modificato += () => modifiche++;

        Assert.False(controllerTest.CreaPunto(new Coordinate2D(1, 2)));

        Assert.Single(documentoTest.Layers);
        Assert.Same(nascosto, documentoTest.Layers[0]);
        Assert.Empty(documentoTest.Entita);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Empty(snapshots);
        Assert.Equal(0, modifiche);
        Assert.Equal(
            "Impossibile creare entità: il layer di destinazione è nascosto.",
            Assert.Single(messaggi));

        Assert.True(controllerTest.ImpostaVisibilitaLayer("Nascosto", true));
        Assert.True(controllerTest.CreaPunto(new Coordinate2D(1, 2)));
        Assert.Equal(0, Assert.IsType<Punto>(Assert.Single(documentoTest.Entita)).Id);
    }

    [Fact]
    public void CreaLinea_ConEstremiCoincidenti_RestituisceFalseSenzaConsumareIdOModificareStato()
    {
        var (documentoTest, controllerTest, esistente, corrente, _) = CreaScenario();
        var prima = controllerTest.GetSnapshot();
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        var modifiche = 0;
        controllerTest.Messaggio += messaggi.Add;
        controllerTest.StatoCambiato += snapshots.Add;
        controllerTest.Modificato += () => modifiche++;

        Assert.False(controllerTest.CreaLinea(new Coordinate2D(3.5, -2), new Coordinate2D(3.5, -2)));
        Assert.False(controllerTest.CreaLinea(new Coordinate2D(-0.0, 0.0), new Coordinate2D(0.0, -0.0)));

        Assert.Equal(1, documentoTest.ContaEntita());
        Assert.Same(esistente, Assert.Single(documentoTest.Entita));
        Assert.Same(esistente, controllerTest.EntitaSelezionata);
        Assert.Same(corrente, controllerTest.LayerCorrente);
        AssertSnapshotUguale(prima, controllerTest.GetSnapshot());
        Assert.Empty(snapshots);
        Assert.Equal(0, modifiche);
        Assert.Equal(2, messaggi.Count);
        Assert.All(messaggi, messaggio => Assert.Equal(
            "Impossibile creare la linea: gli estremi devono essere distinti.",
            messaggio));

        Assert.True(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(1, 0)));
        var linea = Assert.IsType<Linea>(documentoTest.Entita[^1]);
        Assert.Equal((0, 1, 2), (linea.Inizio.Id, linea.Fine.Id, linea.Id));
    }

    [Fact]
    public void CreaLinea_ConEstremiDistintiSottoLaSogliaDelTool_CreaLinea()
    {
        var documentoTest = new DocumentoCAD("Test");
        var layer = documentoTest.CreaLayer("Principale");
        var controllerTest = new EditorController(documentoTest);

        Assert.True(controllerTest.CreaLinea(new Coordinate2D(0, 0), new Coordinate2D(0.01, 0)));

        var linea = Assert.IsType<Linea>(Assert.Single(documentoTest.Entita));
        Assert.Same(layer, linea.Layer);
        Assert.Equal(0.01, linea.Fine.X);
    }

    private static int[] IdUtilizzati(DocumentoCAD documento)
    {
        return documento.Entita
            .SelectMany(entita => entita switch
            {
                Linea linea => new[] { linea.Id, linea.Inizio.Id, linea.Fine.Id },
                FiguraGeometrica figura => new[] { figura.Id }
                    .Concat(figura.Vertici.Select(vertice => vertice.Id)),
                _ => new[] { entita.Id }
            })
            .OrderBy(id => id)
            .ToArray();
    }

    private static (
        DocumentoCAD Documento,
        EditorController Controller,
        Punto Esistente,
        Punto Esterno,
        Layer Corrente,
        EditorSnapshot Prima) CreaScenarioEsaurimentoId()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var corrente = documento.CreaLayer("Corrente");
        var esistente = new Punto(int.MaxValue, "Esistente", Colore.Verde, layer, 1, 1);
        documento.AggiungiEntita(esistente);
        var controller = new EditorController(documento, int.MaxValue - 2);
        var esterno = new Punto(10, "Esterno", Colore.Rosso, layer, 2, 2);
        documento.AggiungiEntita(esterno);
        controller.ImpostaLayerCorrente(corrente);
        controller.Seleziona(esistente);
        return (documento, controller, esistente, esterno, corrente, controller.GetSnapshot());
    }

    private static (DocumentoCAD Documento, EditorController Controller, Punto Esistente, Layer Corrente, EditorSnapshot Prima) CreaScenario()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var corrente = documento.CreaLayer("Corrente");
        var esistente = new Punto(10, "Esistente", Colore.Verde, layer, 5, 5);
        documento.AggiungiEntita(esistente);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(corrente);
        controller.Seleziona(esistente);
        return (documento, controller, esistente, corrente, controller.GetSnapshot());
    }

    private static void AssertSnapshotUguale(EditorSnapshot atteso, EditorSnapshot attuale)
    {
        Assert.Equal(atteso.NomeLayerCorrente, attuale.NomeLayerCorrente);
        Assert.Equal(atteso.IdEntitaSelezionata, attuale.IdEntitaSelezionata);
        Assert.Equal(atteso.Layers, attuale.Layers);
        Assert.Equal(atteso.EntitaVisibili.Count, attuale.EntitaVisibili.Count);

        for (var indice = 0; indice < atteso.EntitaVisibili.Count; indice++)
        {
            var prima = atteso.EntitaVisibili[indice];
            var seconda = attuale.EntitaVisibili[indice];
            Assert.Equal(
                (prima.Id, prima.Nome, prima.Tipo, prima.ColoreArgb, prima.NomeLayer),
                (seconda.Id, seconda.Nome, seconda.Tipo, seconda.ColoreArgb, seconda.NomeLayer));
            Assert.Equal(prima.Vertici, seconda.Vertici);
        }
    }
}
