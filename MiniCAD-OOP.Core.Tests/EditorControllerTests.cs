using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.Core.Tests;

public class EditorControllerTests
{
    private readonly DocumentoCAD documento = new("Test");
    private readonly Layer layer = new("Principale");
    private readonly Punto punto;
    private readonly EditorController controller;
    private readonly List<string> messaggi = new();

    public EditorControllerTests()
    {
        punto = new Punto(1, "P", Colore.Verde, layer, 2, 3);
        documento.AggiungiEntita(punto);
        controller = new EditorController(documento);
        controller.Messaggio += messaggi.Add;
    }

    [Fact]
    public void AggiungiEntita_AggiornaDocumentoENotificaLaVista()
    {
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        controller.AggiungiEntita(new Punto(2, "Q", Colore.Blu, layer, 0, 0));

        Assert.Equal(2, documento.ContaEntita());
        Assert.Equal(1, modifiche);
        Assert.Equal("Aggiunta Q. Entità nel documento: 2.", Assert.Single(messaggi));
    }

    [Fact]
    public void AggiungiEntita_ConLayerEntitaNascosto_NonAggiungeENonNotifica()
    {
        var nascosto = documento.CreaLayer("Nascosto");
        Assert.True(controller.ImpostaVisibilitaLayer("Nascosto", false));
        var stati = 0;
        var modifiche = 0;
        controller.StatoCambiato += _ => stati++;
        controller.Modificato += () => modifiche++;

        controller.AggiungiEntita(new Punto(2, "Q", Colore.Blu, nascosto, 0, 0));

        Assert.Equal(1, documento.ContaEntita());
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal(0, stati);
        Assert.Equal(0, modifiche);
        Assert.Equal(
            "Impossibile creare entità: il layer di destinazione è nascosto.",
            Assert.Single(messaggi));
    }

    [Fact]
    public void AggiungiEntita_ConLayerCorrenteNascostoEdEntitaSuLayerVisibile_Aggiunge()
    {
        Assert.True(controller.ImpostaVisibilitaLayer("Principale", false));
        controller.ImpostaLayerCorrente(layer);
        var visibile = documento.CreaLayer("Visibile");
        var nuova = new Punto(2, "Q", Colore.Blu, visibile, 4, 5);

        controller.AggiungiEntita(nuova);

        Assert.False(controller.LayerCorrente.Visibile);
        Assert.Equal(2, documento.ContaEntita());
        Assert.Same(nuova, documento.Entita[^1]);
        Assert.Equal("Aggiunta Q. Entità nel documento: 2.", Assert.Single(messaggi));
    }

    [Fact]
    public void Seleziona_NotificaSoloSeCambiaLaDisponibilita()
    {
        var notifiche = new List<bool>();
        controller.DisponibilitaSelezioneCambiata += notifiche.Add;

        controller.Seleziona(punto);
        controller.Seleziona(punto);
        controller.Seleziona(null);

        Assert.Equal(new[] { true, false }, notifiche);
    }

    [Fact]
    public void EliminaSelezionata_RimuoveEntitaESelezione()
    {
        controller.Seleziona(punto);

        Assert.True(controller.EliminaSelezionata());
        Assert.Empty(documento.Entita);
        Assert.Null(controller.EntitaSelezionata);
        Assert.False(controller.EliminaSelezionata());
    }

    [Fact]
    public void Sposta_SostituisceEntitaEMantieneLaSelezione()
    {
        EntitaGeometrica? spostata = null;
        controller.EntitaSpostata += entita => spostata = entita;
        controller.Seleziona(punto);

        controller.Sposta(punto, 3, -2);

        var nuovo = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal((5d, 1d), (nuovo.X, nuovo.Y));
        Assert.Same(nuovo, controller.EntitaSelezionata);
        Assert.Same(nuovo, spostata);
    }

    [Fact]
    public void Sposta_EntitaNonSelezionata_NonModificaIlDocumento()
    {
        controller.Sposta(punto, 1, 1);

        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Single(messaggi);
    }

    [Fact]
    public void Sposta_ConDeltaNonValido_NonModificaIlDocumento()
    {
        controller.Seleziona(punto);

        controller.Sposta(punto, double.NaN, 0);

        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Same(punto, controller.EntitaSelezionata);
    }

    [Fact]
    public void CreaLayer_LoRendeCorrente()
    {
        Assert.True(controller.CreaLayer("Quote"));

        Assert.Equal("Quote", controller.LayerCorrente.Nome);
        Assert.Equal(2, documento.Layers.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("principale")]
    public void CreaLayer_ConNomeNonValido_LasciaTuttoInvariato(string nome)
    {
        Assert.False(controller.CreaLayer(nome));

        Assert.Same(layer, controller.LayerCorrente);
        Assert.Single(documento.Layers);
        Assert.Single(messaggi);
    }

    [Fact]
    public void NascondereIlLayer_DeselezionaLEntita()
    {
        controller.Seleziona(punto);

        controller.ImpostaVisibilita(layer, false);

        Assert.False(layer.Visibile);
        Assert.Null(controller.EntitaSelezionata);
    }

    [Fact]
    public void ImpostaColore_CambiaIlLayerENotificaLaVista()
    {
        var notifiche = 0;
        controller.LayerCambiati += () => notifiche++;

        controller.ImpostaColore(layer, Colore.Rosso);

        Assert.Equal(Colore.Rosso, punto.ColoreVisualizzato);
        Assert.Equal(1, notifiche);
    }

    [Fact]
    public void AssegnaSelezione_SpostaEntitaSulLayerCorrente()
    {
        controller.CreaLayer("Quote");
        controller.Seleziona(punto);

        controller.AssegnaSelezioneAlLayerCorrente();

        Assert.Same(controller.LayerCorrente, punto.Layer);
        Assert.Same(punto, controller.EntitaSelezionata);
    }

    [Fact]
    public void ImpostaLayerCorrente_EsternoAlDocumento_VieneRifiutato()
    {
        Assert.Throws<ArgumentException>(() => controller.ImpostaLayerCorrente(new Layer("Altro")));
    }

    [Fact]
    public void GeneraId_SaltaGliIdGiaUsati()
    {
        Assert.Equal(0, controller.GeneraId());
        Assert.Equal(2, controller.GeneraId());
    }

    [Fact]
    public void DocumentoVuoto_CreaIlLayerSoloQuandoServe()
    {
        var vuoto = new DocumentoCAD("Vuoto");
        var altro = new EditorController(vuoto);
        Assert.Empty(vuoto.Layers);

        Assert.Equal("Principale", altro.LayerCorrente.Nome);
        Assert.Single(vuoto.Layers);
    }
}
