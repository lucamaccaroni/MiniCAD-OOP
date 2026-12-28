using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.Core.Tests;

public sealed class EditorControllerNotificationTests
{
    [Fact]
    public void CreazioneGeometrie_EmiteUnSoloStatoCambiatoConSnapshotAggiornato()
    {
        var casi = new (TipoEntita Tipo, Func<EditorController, bool> Crea)[]
        {
            (TipoEntita.Punto, controller => controller.CreaPunto(new Coordinate2D(1, 2))),
            (TipoEntita.Linea, controller => controller.CreaLinea(
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0))),
            (TipoEntita.Triangolo, controller => controller.CreaTriangolo(new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0),
                new Coordinate2D(0, 2)
            })),
            (TipoEntita.Rettangolo, controller => controller.CreaRettangolo(new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(4, 0),
                new Coordinate2D(4, 2),
                new Coordinate2D(0, 2)
            })),
            (TipoEntita.Quadrato, controller => controller.CreaQuadrato(new[]
            {
                new Coordinate2D(2, 2),
                new Coordinate2D(0, 2),
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0)
            }))
        };

        foreach (var (tipo, crea) in casi)
        {
            var documento = new DocumentoCAD("Test");
            var controller = new EditorController(documento);
            var snapshots = new List<EditorSnapshot>();
            controller.StatoCambiato += snapshots.Add;

            Assert.True(crea(controller));

            var snapshot = Assert.Single(snapshots);
            var dato = Assert.Single(snapshot.EntitaVisibili);
            Assert.Equal(tipo, dato.Tipo);
            Assert.Equal("Principale", snapshot.NomeLayerCorrente);
            Assert.Equal(new[] { new LayerViewData("Principale", true, null) }, snapshot.Layers);
            Assert.Equal("Principale", dato.NomeLayer);
            Assert.Equal(unchecked((int)0xFF0000FF), dato.ColoreArgb);
            Assert.Null(snapshot.IdEntitaSelezionata);
        }
    }

    [Fact]
    public void Selezione_EmiteUnSoloStatoCambiatoConIdSelezionato()
    {
        var (_, _, punto, controller) = CreaDocumentoConPunto();
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.SelezionaPerId(punto.Id));

        var snapshot = Assert.Single(snapshots);
        Assert.Equal(punto.Id, snapshot.IdEntitaSelezionata);
        Assert.Same(punto, controller.EntitaSelezionata);
    }

    [Fact]
    public void Deselezione_EmiteUnSoloStatoCambiatoConIdNull()
    {
        var (_, _, _, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.SelezionaPerId(null));

        var snapshot = Assert.Single(snapshots);
        Assert.Null(snapshot.IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);
    }

    [Fact]
    public void Spostamento_EmiteUnSoloStatoCambiatoConCoordinateAggiornate()
    {
        var (_, _, punto, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.SpostaSelezionata(3, -4));

        var snapshot = Assert.Single(snapshots);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal(punto.Id, snapshot.IdEntitaSelezionata);
        Assert.Equal(new[] { new Coordinate2D(4, -2) }, dato.Vertici);
    }

    [Fact]
    public void Cancellazione_EmiteUnSoloStatoCambiatoSenzaDeselezioneDuplicata()
    {
        var (_, _, _, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.EliminaSelezionata());

        var snapshot = Assert.Single(snapshots);
        Assert.Empty(snapshot.EntitaVisibili);
        Assert.Null(snapshot.IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);
    }

    [Fact]
    public void CreazioneLayer_EmiteUnSoloStatoCambiatoConSnapshotAggiornato()
    {
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.CreaLayer("Quote"));

        var snapshot = Assert.Single(snapshots);
        Assert.Equal("Quote", snapshot.NomeLayerCorrente);
        Assert.Equal(new[] { new LayerViewData("Quote", true, null) }, snapshot.Layers);
    }

    [Fact]
    public void CambioLayerCorrente_EmiteUnSoloStatoCambiatoConNomeAggiornato()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        documento.CreaLayer("Secondo");
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.ImpostaLayerCorrentePerNome("secondo"));

        var snapshot = Assert.Single(snapshots);
        Assert.Equal("Secondo", snapshot.NomeLayerCorrente);
        Assert.Equal(2, snapshot.Layers.Count);
    }

    [Fact]
    public void VisibilitaLayer_ConDeselezioneAutomatica_EmiteUnaSolaNotificaPerOperazione()
    {
        var (_, _, _, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.ImpostaVisibilitaLayer("Principale", false));

        var nascosto = Assert.Single(snapshots);
        Assert.False(Assert.Single(nascosto.Layers).Visibile);
        Assert.Empty(nascosto.EntitaVisibili);
        Assert.Null(nascosto.IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);

        Assert.True(controller.ImpostaVisibilitaLayer("Principale", true));

        Assert.Equal(2, snapshots.Count);
        var mostrato = snapshots[1];
        Assert.True(Assert.Single(mostrato.Layers).Visibile);
        Assert.Single(mostrato.EntitaVisibili);
        Assert.Null(mostrato.IdEntitaSelezionata);
    }

    [Fact]
    public void ColoreLayer_EmiteUnSoloStatoCambiatoConColoreAggiornato()
    {
        var (_, _, _, controller) = CreaDocumentoConPunto();
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;
        var rosso = unchecked((int)0xFFFF0000);

        Assert.True(controller.ImpostaColoreLayer("Principale", rosso));

        var snapshot = Assert.Single(snapshots);
        Assert.Equal(rosso, Assert.Single(snapshot.Layers).ColoreArgb);
        Assert.Equal(rosso, Assert.Single(snapshot.EntitaVisibili).ColoreArgb);
    }

    [Fact]
    public void AssegnazioneLayer_EmiteUnSoloStatoCambiatoConLayerAggiornato()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var punto = new Punto(1, "P", Colore.Blu, origine, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        var snapshot = Assert.Single(snapshots);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal("Destinazione", dato.NomeLayer);
        Assert.Equal(punto.Id, snapshot.IdEntitaSelezionata);
        Assert.Same(destinazione, punto.Layer);
    }

    [Fact]
    public void AssegnazioneLayerNascosto_ConDeselezioneAutomatica_EmiteUnaSolaNotifica()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var nascosto = documento.CreaLayer("Nascosto");
        var punto = new Punto(1, "P", Colore.Blu, origine, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(origine);
        Assert.True(controller.SelezionaPerId(punto.Id));
        Assert.True(controller.ImpostaVisibilitaLayer("Nascosto", false));
        Assert.True(controller.ImpostaLayerCorrentePerNome("Nascosto"));
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        var snapshot = Assert.Single(snapshots);
        Assert.Null(snapshot.IdEntitaSelezionata);
        Assert.Empty(snapshot.EntitaVisibili);
        Assert.Equal("Nascosto", snapshot.NomeLayerCorrente);
        Assert.Same(nascosto, punto.Layer);
    }

    [Fact]
    public void OperazioniFalliteSenzaCambiamenti_NonEmitonoStatoCambiato()
    {
        var (documento, _, _, controller) = CreaDocumentoConPunto();
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.False(controller.CreaPunto(new Coordinate2D(double.NaN, 0)));
        Assert.False(controller.CreaTriangolo(new[]
        {
            new Coordinate2D(0, 0),
            new Coordinate2D(2, 2),
            new Coordinate2D(4, 4)
        }));
        Assert.False(controller.SelezionaPerId(999));
        Assert.False(controller.SpostaSelezionata(1, 1));
        Assert.False(controller.EliminaSelezionata());
        Assert.False(controller.CreaLayer("   "));
        Assert.False(controller.CreaLayer("principale"));
        Assert.False(controller.ImpostaLayerCorrentePerNome("Inesistente"));
        Assert.False(controller.ImpostaVisibilitaLayer("Inesistente", false));
        Assert.False(controller.ImpostaColoreLayer("Principale", unchecked((int)0xFFFF0001)));
        Assert.False(controller.ImpostaColoreLayer("Inesistente", null));
        Assert.False(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Empty(snapshots);
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void OperazioniSenzaCambiamentiEffettivi_NonEmitonoStatoCambiato()
    {
        var (_, _, punto, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        var modificheLegacy = 0;
        var layerCambiatiLegacy = 0;
        controller.StatoCambiato += snapshots.Add;
        controller.Modificato += () => modificheLegacy++;
        controller.LayerCambiati += () => layerCambiatiLegacy++;

        Assert.True(controller.SelezionaPerId(punto.Id));
        Assert.True(controller.ImpostaLayerCorrentePerNome("Principale"));
        Assert.True(controller.ImpostaVisibilitaLayer("Principale", true));
        Assert.True(controller.ImpostaColoreLayer("Principale", null));
        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Empty(snapshots);
        Assert.True(modificheLegacy > 0);
        Assert.True(layerCambiatiLegacy > 0);
    }

    [Fact]
    public void SelezionaPerIdNull_SenzaSelezione_NonEmiteStatoCambiato()
    {
        var (_, _, _, controller) = CreaDocumentoConPunto();
        var snapshots = new List<EditorSnapshot>();
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.SelezionaPerId(null));

        Assert.Empty(snapshots);
    }

    [Fact]
    public void SpostamentoLegacyFallito_MantieneEventiLegacySenzaStatoCambiato()
    {
        var (_, _, punto, controller) = CreaDocumentoConPunto(seleziona: true);
        var snapshots = new List<EditorSnapshot>();
        var modificheLegacy = 0;
        var messaggi = new List<string>();
        controller.StatoCambiato += snapshots.Add;
        controller.Modificato += () => modificheLegacy++;
        controller.Messaggio += messaggi.Add;

        controller.Sposta(punto, double.NaN, 0);

        Assert.Empty(snapshots);
        Assert.Equal(1, modificheLegacy);
        Assert.Single(messaggi);
        Assert.Same(punto, controller.EntitaSelezionata);
    }

    [Fact]
    public void StatoCambiato_TrasmetteSnapshotCoerenteConLoStatoFinale()
    {
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        EditorSnapshot? ricevuto = null;
        var verificheNelHandler = 0;
        controller.StatoCambiato += snapshot =>
        {
            ricevuto = snapshot;
            var attuale = controller.GetSnapshot();
            Assert.Equal(snapshot.NomeLayerCorrente, attuale.NomeLayerCorrente);
            Assert.Equal(snapshot.IdEntitaSelezionata, attuale.IdEntitaSelezionata);
            Assert.Equal(snapshot.Layers, attuale.Layers);
            Assert.Equal(snapshot.EntitaVisibili.Count, attuale.EntitaVisibili.Count);
            verificheNelHandler++;
        };

        Assert.True(controller.CreaPunto(new Coordinate2D(3, 4)));

        Assert.Equal(1, verificheNelHandler);
        Assert.NotNull(ricevuto);
        var dato = Assert.Single(ricevuto.EntitaVisibili);
        Assert.Equal(new[] { new Coordinate2D(3, 4) }, dato.Vertici);
        Assert.Equal("Principale", ricevuto.NomeLayerCorrente);
        Assert.Equal(new[] { new LayerViewData("Principale", true, null) }, ricevuto.Layers);
    }

    [Fact]
    public void Messaggio_ConMessaggioDiErrore_VieneRicevutoSenzaStatoCambiato()
    {
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        controller.Messaggio += messaggi.Add;
        controller.StatoCambiato += snapshots.Add;

        Assert.False(controller.CreaLayer("   "));

        Assert.Equal("Scrivi il nome del nuovo layer.", Assert.Single(messaggi));
        Assert.Empty(snapshots);
    }

    [Fact]
    public void Messaggio_ConMessaggioInformativo_VieneRicevutoSeparatoDalloStato()
    {
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        controller.Messaggio += messaggi.Add;
        controller.StatoCambiato += snapshots.Add;

        Assert.True(controller.CreaLayer("Quote"));

        Assert.Equal("Creato il layer Quote.", Assert.Single(messaggi));
        Assert.Single(snapshots);
    }

    [Fact]
    public void Messaggio_SenzaCambiamentiDiStato_NonProvocaStatoCambiato()
    {
        var (_, _, punto, controller) = CreaDocumentoConPunto();
        var messaggi = new List<string>();
        var snapshots = new List<EditorSnapshot>();
        controller.Messaggio += messaggi.Add;
        controller.StatoCambiato += snapshots.Add;

        controller.Sposta(punto, 1, 1);

        Assert.Single(messaggi);
        Assert.Empty(snapshots);
    }

    [Fact]
    public void Contratto_DichiaraEntrambiGliEventiSenzaTipiModel()
    {
        var contratto = typeof(IEditorController);
        var stato = contratto.GetEvent(nameof(IEditorController.StatoCambiato));
        var messaggio = contratto.GetEvent(nameof(IEditorController.Messaggio));

        Assert.NotNull(stato);
        Assert.NotNull(messaggio);
        Assert.Equal(typeof(Action<EditorSnapshot>), stato.EventHandlerType);
        Assert.Equal(typeof(Action<string>), messaggio.EventHandlerType);

        var argomenti = new[]
        {
            stato.EventHandlerType!.GetGenericArguments().Single(),
            messaggio.EventHandlerType!.GetGenericArguments().Single()
        };
        Assert.All(argomenti, argomento =>
        {
            Assert.NotEqual("MiniCAD_OOP.Models", argomento.Namespace);
            Assert.NotEqual("System.Drawing", argomento.Namespace);
            Assert.NotEqual("System.Windows.Forms", argomento.Namespace);
        });

        IEditorController comeContratto = new EditorController(new DocumentoCAD("Test"));
        var notifiche = 0;
        comeContratto.StatoCambiato += _ => notifiche++;
        comeContratto.Messaggio += _ => { };
        Assert.True(comeContratto.CreaLayer("Quote"));
        Assert.Equal(1, notifiche);
    }

    [Fact]
    public void ApiEdEventiLegacy_RimangonoDisponibiliEFunzionanti()
    {
        var tipo = typeof(EditorController);
        foreach (var nomeEvento in new[]
        {
            "Modificato",
            "DisponibilitaSelezioneCambiata",
            "EntitaSpostata",
            "LayerCambiati",
            "Messaggio"
        })
        {
            Assert.NotNull(tipo.GetEvent(nomeEvento));
        }

        foreach (var nomeMetodo in new[]
        {
            "AggiungiEntita",
            "Seleziona",
            "Sposta",
            "ImpostaLayerCorrente",
            "ImpostaVisibilita",
            "ImpostaColore",
            "AssegnaSelezioneAlLayerCorrente"
        })
        {
            Assert.NotNull(tipo.GetMethod(nomeMetodo));
        }

        var (_, layer, punto, controller) = CreaDocumentoConPunto();
        var modifiche = 0;
        var disponibilita = new List<bool>();
        EntitaGeometrica? spostata = null;
        var layerCambiati = 0;
        var messaggi = new List<string>();
        controller.Modificato += () => modifiche++;
        controller.DisponibilitaSelezioneCambiata += disponibilita.Add;
        controller.EntitaSpostata += entita => spostata = entita;
        controller.LayerCambiati += () => layerCambiati++;
        controller.Messaggio += messaggi.Add;

        controller.Seleziona(punto);
        controller.Sposta(punto, 1, 1);
        controller.ImpostaColore(layer, Colore.Rosso);

        Assert.Equal(new[] { true }, disponibilita);
        Assert.NotNull(spostata);
        Assert.Equal(punto.Id, spostata.Id);
        Assert.Equal(3, modifiche);
        Assert.Equal(1, layerCambiati);
        Assert.Equal(Colore.Rosso, layer.Colore);
        Assert.Contains("Spostata P.", messaggi);
    }

    private static (
        DocumentoCAD Documento,
        Layer Layer,
        Punto Punto,
        EditorController Controller) CreaDocumentoConPunto(bool seleziona = false)
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(layer);
        if (seleziona)
        {
            Assert.True(controller.SelezionaPerId(punto.Id));
        }

        return (documento, layer, punto, controller);
    }
}
