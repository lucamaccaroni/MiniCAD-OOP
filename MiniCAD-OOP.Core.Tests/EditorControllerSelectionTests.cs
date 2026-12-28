using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.Core.Tests;

public sealed class EditorControllerSelectionTests
{
    [Fact]
    public void SelezionaPerId_ConIdValidoESelezioneSuccessiva_AggiornaStatoESnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var primo = new Punto(1, "Primo", Colore.Blu, layer, 1, 2);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, layer, 3, 4);
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(secondo);
        var controller = new EditorController(documento);

        Assert.True(controller.SelezionaPerId(primo.Id));
        Assert.Same(primo, controller.EntitaSelezionata);
        Assert.Equal(primo.Id, controller.GetSnapshot().IdEntitaSelezionata);

        Assert.True(controller.SelezionaPerId(secondo.Id));
        Assert.Same(secondo, controller.EntitaSelezionata);
        Assert.Equal(secondo.Id, controller.GetSnapshot().IdEntitaSelezionata);
    }

    [Fact]
    public void SelezionaPerId_ConNull_DeselezionaEAggiornaSnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(punto.Id));

        Assert.True(controller.SelezionaPerId(null));

        Assert.Null(controller.EntitaSelezionata);
        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.True(controller.SelezionaPerId(null));
    }

    [Fact]
    public void SelezionaPerId_ConIdInesistenteOEntitaNascosta_RestituisceFalseEConservaSelezione()
    {
        var documento = new DocumentoCAD("Test");
        var visibile = documento.CreaLayer("Visibile");
        var nascosto = documento.CreaLayer("Nascosto");
        var puntoVisibile = new Punto(1, "Visibile", Colore.Blu, visibile, 1, 1);
        var puntoNascosto = new Punto(2, "Nascosto", Colore.Rosso, nascosto, 2, 2);
        documento.AggiungiEntita(puntoVisibile);
        documento.AggiungiEntita(puntoNascosto);
        var controller = new EditorController(documento);
        controller.ImpostaVisibilita(nascosto, false);
        Assert.True(controller.SelezionaPerId(puntoVisibile.Id));
        var prima = controller.GetSnapshot();

        Assert.False(controller.SelezionaPerId(999));
        Assert.Same(puntoVisibile, controller.EntitaSelezionata);
        AssertSnapshotUguale(prima, controller.GetSnapshot());

        Assert.False(controller.SelezionaPerId(puntoNascosto.Id));
        Assert.Same(puntoVisibile, controller.EntitaSelezionata);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void SelezionaPerId_ECompatibileConSelezionaPerRiferimento()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var primo = new Punto(1, "Primo", Colore.Blu, layer, 1, 1);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, layer, 2, 2);
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(secondo);
        var controller = new EditorController(documento);

        controller.Seleziona(primo);
        Assert.Same(primo, controller.EntitaSelezionata);
        Assert.Equal(primo.Id, controller.GetSnapshot().IdEntitaSelezionata);

        Assert.True(controller.SelezionaPerId(secondo.Id));
        Assert.Same(secondo, controller.EntitaSelezionata);
        Assert.Equal(secondo.Id, controller.GetSnapshot().IdEntitaSelezionata);

        controller.Seleziona(null);
        Assert.Null(controller.EntitaSelezionata);
        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);

        Assert.True(controller.SelezionaPerId(primo.Id));
        Assert.Same(primo, controller.EntitaSelezionata);
        controller.Seleziona(secondo);
        Assert.Same(secondo, controller.EntitaSelezionata);
        Assert.Equal(secondo.Id, controller.GetSnapshot().IdEntitaSelezionata);
    }

    [Fact]
    public void SpostaSelezionata_SpostaPuntoEConservaIdESelezione()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(5, "P", Colore.Blu, layer, 1.5, -2.5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(punto.Id));

        Assert.True(controller.SpostaSelezionata(3.25, -4.5));

        var spostato = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.NotSame(punto, spostato);
        Assert.Equal(5, spostato.Id);
        Assert.Equal((4.75, -7.0), (spostato.X, spostato.Y));
        Assert.Same(spostato, controller.EntitaSelezionata);
        var snapshot = controller.GetSnapshot();
        Assert.Equal(5, snapshot.IdEntitaSelezionata);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal((5, TipoEntita.Punto), (dato.Id, dato.Tipo));
        Assert.Equal(new[] { new Coordinate2D(4.75, -7.0) }, dato.Vertici);
    }

    [Fact]
    public void SpostaSelezionata_SpostaLineaConservandoIdEstremiECoordinate()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var linea = new Linea(
            3,
            "L",
            Colore.Rosso,
            layer,
            new Punto(1, "Inizio", Colore.Blu, layer, 0, 1),
            new Punto(2, "Fine", Colore.Blu, layer, 3, 5));
        documento.AggiungiEntita(linea);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(linea.Id));

        Assert.True(controller.SpostaSelezionata(2, -1));

        var spostata = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.NotSame(linea, spostata);
        Assert.Equal((1, 2, 3), (spostata.Inizio.Id, spostata.Fine.Id, spostata.Id));
        Assert.Equal(new[] { new Coordinate2D(2, 0), new Coordinate2D(5, 4) }, new[]
        {
            new Coordinate2D(spostata.Inizio.X, spostata.Inizio.Y),
            new Coordinate2D(spostata.Fine.X, spostata.Fine.Y)
        });
        Assert.Same(spostata, controller.EntitaSelezionata);
        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((3, TipoEntita.Linea), (dato.Id, dato.Tipo));
        Assert.Equal(new[] { new Coordinate2D(2, 0), new Coordinate2D(5, 4) }, dato.Vertici);
    }

    [Fact]
    public void SpostaSelezionata_SpostaTriangoloRettangoloEQuadratoConservandoVerticiEId()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var triangolo = new Triangolo(10, "T", Colore.Blu, layer, new[]
        {
            new Punto(1, "T1", Colore.Blu, layer, 0, 0),
            new Punto(2, "T2", Colore.Blu, layer, 4, 0),
            new Punto(3, "T3", Colore.Blu, layer, 0, 3)
        });
        var rettangolo = new Rettangolo(20, "R", Colore.Verde, layer, new[]
        {
            new Punto(4, "R1", Colore.Verde, layer, 0, 0),
            new Punto(5, "R2", Colore.Verde, layer, 4, 0),
            new Punto(6, "R3", Colore.Verde, layer, 4, 2),
            new Punto(7, "R4", Colore.Verde, layer, 0, 2)
        });
        var quadrato = new Quadrato(30, "Q", Colore.Rosso, layer, new[]
        {
            new Punto(8, "Q1", Colore.Rosso, layer, 0, 0),
            new Punto(9, "Q2", Colore.Rosso, layer, 2, 0),
            new Punto(10, "Q3", Colore.Rosso, layer, 2, 2),
            new Punto(11, "Q4", Colore.Rosso, layer, 0, 2)
        });
        documento.AggiungiEntita(triangolo);
        documento.AggiungiEntita(rettangolo);
        documento.AggiungiEntita(quadrato);
        var controller = new EditorController(documento);

        Assert.True(controller.SelezionaPerId(triangolo.Id));
        Assert.True(controller.SpostaSelezionata(1, 2));
        var triangoloSpostato = Assert.IsType<Triangolo>(documento.Entita[0]);
        Assert.Equal(10, triangoloSpostato.Id);
        Assert.Equal(new[] { 1, 2, 3 }, triangoloSpostato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[] { new Coordinate2D(1, 2), new Coordinate2D(5, 2), new Coordinate2D(1, 5) },
            triangoloSpostato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.Equal(
            new[] { new Coordinate2D(1, 2), new Coordinate2D(5, 2), new Coordinate2D(1, 5) },
            controller.GetSnapshot().EntitaVisibili.Single(dato => dato.Id == 10).Vertici);

        Assert.True(controller.SelezionaPerId(rettangolo.Id));
        Assert.True(controller.SpostaSelezionata(-2, 3));
        var rettangoloSpostato = Assert.IsType<Rettangolo>(documento.Entita[1]);
        Assert.Equal(20, rettangoloSpostato.Id);
        Assert.Equal(new[] { 4, 5, 6, 7 }, rettangoloSpostato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(-2, 3),
                new Coordinate2D(2, 3),
                new Coordinate2D(2, 5),
                new Coordinate2D(-2, 5)
            },
            rettangoloSpostato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(-2, 3),
                new Coordinate2D(2, 3),
                new Coordinate2D(2, 5),
                new Coordinate2D(-2, 5)
            },
            controller.GetSnapshot().EntitaVisibili.Single(dato => dato.Id == 20).Vertici);

        Assert.True(controller.SelezionaPerId(quadrato.Id));
        Assert.True(controller.SpostaSelezionata(5, -4));
        var quadratoSpostato = Assert.IsType<Quadrato>(documento.Entita[2]);
        Assert.Equal(30, quadratoSpostato.Id);
        Assert.Equal(new[] { 8, 9, 10, 11 }, quadratoSpostato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(5, -4),
                new Coordinate2D(7, -4),
                new Coordinate2D(7, -2),
                new Coordinate2D(5, -2)
            },
            quadratoSpostato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(5, -4),
                new Coordinate2D(7, -4),
                new Coordinate2D(7, -2),
                new Coordinate2D(5, -2)
            },
            controller.GetSnapshot().EntitaVisibili.Single(dato => dato.Id == 30).Vertici);
        Assert.Same(quadratoSpostato, controller.EntitaSelezionata);
        Assert.Equal(30, controller.GetSnapshot().IdEntitaSelezionata);
    }

    [Fact]
    public void SpostaSelezionata_SenzaSelezione_RestituisceFalseESenzaModifiche()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1, 1);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        var prima = controller.GetSnapshot();

        Assert.False(controller.SpostaSelezionata(2, 3));

        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(punto, Assert.Single(documento.Entita));
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void SpostaSelezionata_ConDeltaNonFiniti_RestituisceFalseEConservaStato()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1.5, -2.5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var prima = controller.GetSnapshot();
        var deltaNonValidi = new[]
        {
            (double.NaN, 0d),
            (0d, double.NaN),
            (double.PositiveInfinity, 0d),
            (0d, double.NegativeInfinity)
        };

        foreach (var (deltaX, deltaY) in deltaNonValidi)
        {
            Assert.False(controller.SpostaSelezionata(deltaX, deltaY));
            Assert.Same(punto, controller.EntitaSelezionata);
            Assert.Same(punto, Assert.Single(documento.Entita));
            Assert.Equal((1.5, -2.5), (punto.X, punto.Y));
            AssertSnapshotUguale(prima, controller.GetSnapshot());
        }
    }

    [Fact]
    public void SpostaSelezionata_ConDeltaZero_MantieneCoordinateIdESelezione()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(7, "P", Colore.Blu, layer, 1.25, -2.5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var prima = controller.GetSnapshot();

        Assert.True(controller.SpostaSelezionata(0, 0));

        var spostato = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal((7, 1.25, -2.5), (spostato.Id, spostato.X, spostato.Y));
        Assert.Same(spostato, controller.EntitaSelezionata);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void SpostaSelezionata_ConEntitaNonPiuPresente_RestituisceFalseEConservaSelezione()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var selezionata = new Punto(1, "Selezionata", Colore.Blu, layer, 1, 1);
        var altra = new Punto(2, "Altra", Colore.Rosso, layer, 2, 2);
        documento.AggiungiEntita(selezionata);
        documento.AggiungiEntita(altra);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(selezionata.Id));
        Assert.True(documento.EliminaEntita(selezionata.Id));
        var prima = controller.GetSnapshot();

        Assert.False(controller.SpostaSelezionata(1, 1));

        Assert.Same(selezionata, controller.EntitaSelezionata);
        Assert.Same(altra, Assert.Single(documento.Entita));
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(new[] { 2 }, IdUtilizzati(documento));
    }

    [Fact]
    public void SpostaSelezionata_ConLayerNascosto_RestituisceFalseESenzaModifiche()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var corrente = documento.CreaLayer("Corrente");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1, 1);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(corrente);
        Assert.True(controller.SelezionaPerId(punto.Id));
        layer.Disattiva();
        var prima = controller.GetSnapshot();

        Assert.False(controller.SpostaSelezionata(2, 3));

        Assert.Same(punto, controller.EntitaSelezionata);
        Assert.Same(corrente, controller.LayerCorrente);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal((1, 1), (punto.X, punto.Y));
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void SpostaSelezionata_ConGeometriaRifiutataDalModel_NonLasciaModificheParziali()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var linea = new Linea(
            3,
            "L",
            Colore.Blu,
            layer,
            new Punto(1, "Inizio", Colore.Blu, layer, double.MaxValue, 0),
            new Punto(2, "Fine", Colore.Blu, layer, 0, 1));
        documento.AggiungiEntita(linea);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(linea.Id));
        var prima = controller.GetSnapshot();

        Assert.False(controller.SpostaSelezionata(double.MaxValue, 0));

        Assert.Same(linea, Assert.Single(documento.Entita));
        Assert.Equal(new[] { 1, 2, 3 }, IdUtilizzati(documento));
        Assert.Equal((double.MaxValue, 0d), (linea.Inizio.X, linea.Inizio.Y));
        Assert.Equal((0d, 1d), (linea.Fine.X, linea.Fine.Y));
        Assert.Same(linea, controller.EntitaSelezionata);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void EliminaSelezionata_RimuoveEntitaSelezionataEAggiornaSnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var corrente = documento.CreaLayer("Corrente");
        var daEliminare = new Punto(1, "Da eliminare", Colore.Blu, layer, 0, 0);
        var daConservare = new Punto(2, "Da conservare", Colore.Rosso, layer, 1, 1);
        documento.AggiungiEntita(daEliminare);
        documento.AggiungiEntita(daConservare);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(corrente);
        Assert.True(controller.SelezionaPerId(daEliminare.Id));

        Assert.True(controller.EliminaSelezionata());

        Assert.Same(daConservare, Assert.Single(documento.Entita));
        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(corrente, controller.LayerCorrente);
        var snapshot = controller.GetSnapshot();
        Assert.Null(snapshot.IdEntitaSelezionata);
        Assert.Equal("Corrente", snapshot.NomeLayerCorrente);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal((2, "Da conservare"), (dato.Id, dato.Nome));
        Assert.Equal(new[] { 2 }, IdUtilizzati(documento));
    }

    [Fact]
    public void EliminaSelezionata_SenzaSelezioneOConSelezioneNonPiuPresente_RestituisceFalse()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var primo = new Punto(1, "Primo", Colore.Blu, layer, 0, 0);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, layer, 1, 1);
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(secondo);
        var controller = new EditorController(documento);
        var prima = controller.GetSnapshot();

        Assert.False(controller.EliminaSelezionata());
        AssertSnapshotUguale(prima, controller.GetSnapshot());

        Assert.True(controller.SelezionaPerId(primo.Id));
        Assert.True(documento.EliminaEntita(primo.Id));
        Assert.False(controller.EliminaSelezionata());
        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(secondo, Assert.Single(documento.Entita));
    }

    [Fact]
    public void EliminaSelezionata_ConIstanzaObsoletaEIdRiutilizzato_NonEliminaNuovaEntita()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var originale = new Punto(10, "Originale", Colore.Blu, layer, 1, 2);
        documento.AggiungiEntita(originale);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(originale.Id));

        Assert.True(documento.EliminaEntita(originale.Id));
        var sostituto = new Punto(10, "Sostituto", Colore.Rosso, layer, 4, 5);
        documento.AggiungiEntita(sostituto);

        Assert.False(controller.EliminaSelezionata());

        Assert.Same(sostituto, Assert.Single(documento.Entita));
        Assert.Equal((10, "Sostituto", 4d, 5d), (sostituto.Id, sostituto.Nome, sostituto.X, sostituto.Y));
        Assert.Null(controller.EntitaSelezionata);
        var snapshot = controller.GetSnapshot();
        Assert.Null(snapshot.IdEntitaSelezionata);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal((10, "Sostituto", TipoEntita.Punto), (dato.Id, dato.Nome, dato.Tipo));
        Assert.Equal(new[] { new Coordinate2D(4, 5) }, dato.Vertici);
        Assert.Equal(new[] { 10 }, IdUtilizzati(documento));
    }

    [Fact]
    public void EliminaSelezionata_DopoCancellazione_ConsenteNuovaSelezioneENonRiutilizzaId()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var controller = new EditorController(documento);
        Assert.True(controller.CreaPunto(new Coordinate2D(0, 0)));
        Assert.True(controller.CreaPunto(new Coordinate2D(1, 1)));
        Assert.True(controller.SelezionaPerId(0));
        Assert.True(controller.EliminaSelezionata());
        Assert.Null(controller.EntitaSelezionata);

        Assert.True(controller.SelezionaPerId(1));
        Assert.Equal(1, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.True(controller.CreaPunto(new Coordinate2D(2, 2)));
        Assert.Equal(new[] { 1, 2 }, IdUtilizzati(documento));
        Assert.Equal(1, controller.GetSnapshot().IdEntitaSelezionata);

        Assert.True(controller.EliminaSelezionata());
        Assert.Null(controller.EntitaSelezionata);
        Assert.Equal(new[] { 2 }, IdUtilizzati(documento));
    }

    [Fact]
    public void IEditorController_EsponeSelezioneSpostamentoECancellazioneSenzaTipiModelODiRendering()
    {
        var metodi = typeof(IEditorController).GetMethods();
        var attesi = new (string Nome, Type[] Parametri, Type Ritorno)[]
        {
            ("SelezionaPerId", new[] { typeof(int?) }, typeof(bool)),
            ("SpostaSelezionata", new[] { typeof(double), typeof(double) }, typeof(bool)),
            ("EliminaSelezionata", Type.EmptyTypes, typeof(bool))
        };

        foreach (var (nome, parametri, ritorno) in attesi)
        {
            var metodo = metodi.Single(candidato => candidato.Name == nome);
            Assert.Equal(ritorno, metodo.ReturnType);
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
    public void ApiPrecedenti_RimangonoDisponibiliECondividonoLoStatoConLeNuoveOperazioni()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);

        controller.Seleziona(punto);
        controller.Sposta(punto, 1, 1);

        var spostato = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal((2d, 3d), (spostato.X, spostato.Y));
        Assert.Equal(1, controller.GetSnapshot().IdEntitaSelezionata);

        Assert.True(controller.SelezionaPerId(spostato.Id));
        Assert.Same(spostato, controller.EntitaSelezionata);
        Assert.True(controller.EliminaSelezionata());
        Assert.Empty(documento.Entita);
        Assert.Null(controller.EntitaSelezionata);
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
