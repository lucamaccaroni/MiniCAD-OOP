using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.Core.Tests;

public sealed class EditorControllerLayerTests
{
    [Fact]
    public void CreaLayer_ConNomeValido_CreaImpostaCorrenteEAggiornaSnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        var modifiche = 0;
        var layerCambiati = 0;
        controller.Modificato += () => modifiche++;
        controller.LayerCambiati += () => layerCambiati++;

        Assert.True(controller.CreaLayer("  Nuovo  "));

        var layer = Assert.Single(documento.Layers);
        Assert.Equal("Nuovo", layer.Nome);
        Assert.Same(layer, controller.LayerCorrente);
        var snapshot = controller.GetSnapshot();
        Assert.Equal("Nuovo", snapshot.NomeLayerCorrente);
        Assert.Equal(new[] { new LayerViewData("Nuovo", true, null) }, snapshot.Layers);
        Assert.Equal(1, modifiche);
        Assert.Equal(1, layerCambiati);
    }

    [Fact]
    public void CreaLayer_ConNomeNulloVuotoOSpazi_RestituisceFalseEConservaStato()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        var prima = controller.GetSnapshot();
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        Assert.False(controller.CreaLayer(null!));
        Assert.False(controller.CreaLayer(""));
        Assert.False(controller.CreaLayer("   "));

        Assert.Same(principale, controller.LayerCorrente);
        Assert.Single(documento.Layers);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(0, modifiche);
    }

    [Fact]
    public void CreaLayer_ConNomeDuplicatoAncheConMaiuscoleDiverse_RestituisceFalseEConservaCorrente()
    {
        var documento = new DocumentoCAD("Test");
        documento.CreaLayer("Principale");
        var corrente = documento.CreaLayer("Corrente");
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(corrente);
        var prima = controller.GetSnapshot();
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        Assert.False(controller.CreaLayer("principale"));
        Assert.False(controller.CreaLayer("  CORRENTE  "));

        Assert.Same(corrente, controller.LayerCorrente);
        Assert.Equal(2, documento.Layers.Count);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(0, modifiche);
    }

    [Fact]
    public void ImpostaLayerCorrentePerNome_ConNomeValidoCaseInsensitive_AggiornaStatoESnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        var secondo = documento.CreaLayer("Secondo");
        var punto = new Punto(1, "P", Colore.Blu, principale, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var modifiche = 0;
        var layerCambiati = 0;
        controller.Modificato += () => modifiche++;
        controller.LayerCambiati += () => layerCambiati++;

        Assert.True(controller.ImpostaLayerCorrentePerNome("  sEcOnDo  "));

        Assert.Same(secondo, controller.LayerCorrente);
        Assert.Same(punto, controller.EntitaSelezionata);
        var snapshot = controller.GetSnapshot();
        Assert.Equal("Secondo", snapshot.NomeLayerCorrente);
        Assert.Equal(punto.Id, snapshot.IdEntitaSelezionata);
        Assert.Equal(1, modifiche);
        Assert.Equal(1, layerCambiati);
    }

    [Fact]
    public void ImpostaLayerCorrentePerNome_ConNomeNonValidoOInesistente_RestituisceFalseEConservaStato()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        documento.CreaLayer("Secondo");
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        var prima = controller.GetSnapshot();
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        Assert.False(controller.ImpostaLayerCorrentePerNome(null!));
        Assert.False(controller.ImpostaLayerCorrentePerNome(""));
        Assert.False(controller.ImpostaLayerCorrentePerNome("   "));
        Assert.False(controller.ImpostaLayerCorrentePerNome("Inesistente"));

        Assert.Same(principale, controller.LayerCorrente);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(0, modifiche);
    }

    [Fact]
    public void ImpostaVisibilitaLayer_NascondendoERiattivando_AggiornaSnapshotEntitaESelezione()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        var altro = documento.CreaLayer("Altro");
        var punto = new Punto(1, "P", Colore.Blu, principale, 1, 2);
        var puntoAltro = new Punto(2, "Q", Colore.Rosso, altro, 3, 4);
        documento.AggiungiEntita(punto);
        documento.AggiungiEntita(puntoAltro);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        Assert.True(controller.SelezionaPerId(punto.Id));

        Assert.True(controller.ImpostaVisibilitaLayer("principale", false));

        Assert.False(principale.Visibile);
        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(punto, documento.Entita[0]);
        Assert.Same(puntoAltro, documento.Entita[1]);
        var nascosto = controller.GetSnapshot();
        Assert.Equal(new LayerViewData("Principale", false, null),
            Assert.Single(nascosto.Layers, layer => layer.Nome == "Principale"));
        Assert.Equal(new LayerViewData("Altro", true, null),
            Assert.Single(nascosto.Layers, layer => layer.Nome == "Altro"));
        Assert.Equal(new[] { 2 }, nascosto.EntitaVisibili.Select(dato => dato.Id));
        Assert.Null(nascosto.IdEntitaSelezionata);

        Assert.True(controller.ImpostaVisibilitaLayer("PRINCIPALE", true));

        Assert.True(principale.Visibile);
        Assert.Null(controller.EntitaSelezionata);
        var visibile = controller.GetSnapshot();
        Assert.Equal(new LayerViewData("Principale", true, null),
            Assert.Single(visibile.Layers, layer => layer.Nome == "Principale"));
        Assert.Equal(new[] { 1, 2 }, visibile.EntitaVisibili.Select(dato => dato.Id).OrderBy(id => id));
        Assert.Equal(2, documento.ContaEntita());
    }

    [Fact]
    public void ImpostaVisibilitaLayer_ConLayerInesistenteONomeNonValido_RestituisceFalseEConservaStato()
    {
        var documento = new DocumentoCAD("Test");
        var principale = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Blu, principale, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(principale);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var prima = controller.GetSnapshot();
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        Assert.False(controller.ImpostaVisibilitaLayer("Inesistente", false));
        Assert.False(controller.ImpostaVisibilitaLayer(null!, false));
        Assert.False(controller.ImpostaVisibilitaLayer("", true));
        Assert.False(controller.ImpostaVisibilitaLayer("   ", true));

        Assert.True(principale.Visibile);
        Assert.Same(punto, controller.EntitaSelezionata);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(0, modifiche);
    }

    [Fact]
    public void ImpostaColoreLayer_ConTuttiIColoriSupportati_AggiornaLayerEntitaESnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Nero, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        var colori = new (int Argb, Colore Colore)[]
        {
            (unchecked((int)0xFF000000), Colore.Nero),
            (unchecked((int)0xFFFF0000), Colore.Rosso),
            (unchecked((int)0xFF008000), Colore.Verde),
            (unchecked((int)0xFF0000FF), Colore.Blu),
            (unchecked((int)0xFFFFD700), Colore.Giallo),
            (unchecked((int)0xFFFF00FF), Colore.Magenta),
            (unchecked((int)0xFF00FFFF), Colore.Ciano)
        };

        foreach (var (argb, colore) in colori)
        {
            Assert.True(controller.ImpostaColoreLayer("principale", argb));

            Assert.Equal(colore, layer.Colore);
            Assert.Equal(colore, punto.ColoreVisualizzato);
            var snapshot = controller.GetSnapshot();
            Assert.Equal(argb, Assert.Single(snapshot.Layers).ColoreArgb);
            Assert.Equal(argb, Assert.Single(snapshot.EntitaVisibili).ColoreArgb);
        }
    }

    [Fact]
    public void ImpostaColoreLayer_ConNull_RimuoveOverrideEConservaColoreOriginaleEntita()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Verde, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.ImpostaColoreLayer("Principale", unchecked((int)0xFFFF0000)));
        Assert.Equal(Colore.Rosso, punto.ColoreVisualizzato);

        Assert.True(controller.ImpostaColoreLayer("Principale", null));

        Assert.Null(layer.Colore);
        Assert.Equal(Colore.Verde, punto.ColoreVisualizzato);
        var snapshot = controller.GetSnapshot();
        Assert.Null(Assert.Single(snapshot.Layers).ColoreArgb);
        Assert.Equal(unchecked((int)0xFF008000), Assert.Single(snapshot.EntitaVisibili).ColoreArgb);
    }

    [Fact]
    public void ImpostaColoreLayer_ConArgbNonSupportatoOLayerInesistente_RestituisceFalseEConservaStato()
    {
        var documento = new DocumentoCAD("Test");
        var layer = documento.CreaLayer("Principale");
        var punto = new Punto(1, "P", Colore.Verde, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.ImpostaColoreLayer("Principale", unchecked((int)0xFFFFD700)));
        var prima = controller.GetSnapshot();
        var modifiche = 0;
        controller.Modificato += () => modifiche++;

        Assert.False(controller.ImpostaColoreLayer("Principale", unchecked((int)0xFFFF0001)));
        Assert.False(controller.ImpostaColoreLayer("Principale", unchecked((int)0x00FF0000)));
        Assert.False(controller.ImpostaColoreLayer("Principale", 0));
        Assert.False(controller.ImpostaColoreLayer("Inesistente", unchecked((int)0xFFFF0000)));
        Assert.False(controller.ImpostaColoreLayer("Inesistente", null));
        Assert.False(controller.ImpostaColoreLayer(null!, null));
        Assert.False(controller.ImpostaColoreLayer("", unchecked((int)0xFFFF0000)));
        Assert.False(controller.ImpostaColoreLayer("   ", null));

        Assert.Equal(Colore.Giallo, layer.Colore);
        Assert.Equal(Colore.Giallo, punto.ColoreVisualizzato);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
        Assert.Equal(0, modifiche);
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_AssegnaPuntoConservandoDatiEAggiornandoSnapshot()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var punto = new Punto(10, "P", Colore.Blu, origine, 1.25, -2.5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);
        Assert.True(controller.SelezionaPerId(punto.Id));
        var modifiche = 0;
        var layerCambiati = 0;
        controller.Modificato += () => modifiche++;
        controller.LayerCambiati += () => layerCambiati++;

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Same(destinazione, punto.Layer);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal((10, 1.25, -2.5), (punto.Id, punto.X, punto.Y));
        Assert.Same(punto, controller.EntitaSelezionata);
        var snapshot = controller.GetSnapshot();
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal((10, TipoEntita.Punto, "Destinazione"), (dato.Id, dato.Tipo, dato.NomeLayer));
        Assert.Equal(new[] { new Coordinate2D(1.25, -2.5) }, dato.Vertici);
        Assert.Equal(1, modifiche);
        Assert.Equal(1, layerCambiati);
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_AssegnaLineaEdEstremiConservandoIdECoordinate()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var inizio = new Punto(1, "Inizio", Colore.Rosso, origine, 0, 1);
        var fine = new Punto(2, "Fine", Colore.Rosso, origine, 3, 5);
        var linea = new Linea(3, "L", Colore.Rosso, origine, inizio, fine);
        documento.AggiungiEntita(linea);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);
        Assert.True(controller.SelezionaPerId(linea.Id));

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        var aggiornata = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Same(linea, aggiornata);
        Assert.Same(destinazione, aggiornata.Layer);
        Assert.Same(destinazione, aggiornata.Inizio.Layer);
        Assert.Same(destinazione, aggiornata.Fine.Layer);
        Assert.Equal((3, 1, 2), (aggiornata.Id, aggiornata.Inizio.Id, aggiornata.Fine.Id));
        Assert.Equal(new[] { new Coordinate2D(0, 1), new Coordinate2D(3, 5) }, new[]
        {
            new Coordinate2D(aggiornata.Inizio.X, aggiornata.Inizio.Y),
            new Coordinate2D(aggiornata.Fine.X, aggiornata.Fine.Y)
        });
        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((3, TipoEntita.Linea, "Destinazione"), (dato.Id, dato.Tipo, dato.NomeLayer));
        Assert.Equal(new[] { new Coordinate2D(0, 1), new Coordinate2D(3, 5) }, dato.Vertici);
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_AssegnaFigureEVerticiConservandoDati()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var triangolo = new Triangolo(10, "T", Colore.Blu, origine, new[]
        {
            new Punto(11, "T1", Colore.Blu, origine, 0, 0),
            new Punto(12, "T2", Colore.Blu, origine, 4, 0),
            new Punto(13, "T3", Colore.Blu, origine, 0, 3)
        });
        var rettangolo = new Rettangolo(20, "R", Colore.Verde, origine, new[]
        {
            new Punto(21, "R1", Colore.Verde, origine, 0, 0),
            new Punto(22, "R2", Colore.Verde, origine, 4, 0),
            new Punto(23, "R3", Colore.Verde, origine, 4, 2),
            new Punto(24, "R4", Colore.Verde, origine, 0, 2)
        });
        var quadrato = new Quadrato(30, "Q", Colore.Rosso, origine, new[]
        {
            new Punto(31, "Q1", Colore.Rosso, origine, 0, 0),
            new Punto(32, "Q2", Colore.Rosso, origine, 2, 0),
            new Punto(33, "Q3", Colore.Rosso, origine, 2, 2),
            new Punto(34, "Q4", Colore.Rosso, origine, 0, 2)
        });
        documento.AggiungiEntita(triangolo);
        documento.AggiungiEntita(rettangolo);
        documento.AggiungiEntita(quadrato);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);

        VerificaAssegnazioneFigura(
            controller,
            triangolo,
            origine,
            destinazione,
            new[] { 11, 12, 13 },
            new[] { new Coordinate2D(0, 0), new Coordinate2D(4, 0), new Coordinate2D(0, 3) },
            TipoEntita.Triangolo);
        VerificaAssegnazioneFigura(
            controller,
            rettangolo,
            origine,
            destinazione,
            new[] { 21, 22, 23, 24 },
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(4, 0),
                new Coordinate2D(4, 2),
                new Coordinate2D(0, 2)
            },
            TipoEntita.Rettangolo);
        VerificaAssegnazioneFigura(
            controller,
            quadrato,
            origine,
            destinazione,
            new[] { 31, 32, 33, 34 },
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0),
                new Coordinate2D(2, 2),
                new Coordinate2D(0, 2)
            },
            TipoEntita.Quadrato);

        Assert.Equal(3, documento.ContaEntita());
        Assert.Equal(new[] { 10, 20, 30 }, documento.Entita.Select(entita => entita.Id));
        Assert.IsType<Triangolo>(documento.Entita.Single(entita => entita.Id == 10));
        Assert.IsType<Rettangolo>(documento.Entita.Single(entita => entita.Id == 20));
        Assert.IsType<Quadrato>(documento.Entita.Single(entita => entita.Id == 30));
    }

    [Fact]
    public void AssegnaSelezioneAlLayerCorrente_Legacy_AggiornaAncheEstremiEVertici()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var linea = new Linea(
            3,
            "L",
            Colore.Rosso,
            origine,
            new Punto(1, "Inizio", Colore.Rosso, origine, 0, 1),
            new Punto(2, "Fine", Colore.Rosso, origine, 3, 5));
        var triangolo = new Triangolo(10, "T", Colore.Blu, origine, new[]
        {
            new Punto(11, "T1", Colore.Blu, origine, 0, 0),
            new Punto(12, "T2", Colore.Blu, origine, 4, 0),
            new Punto(13, "T3", Colore.Blu, origine, 0, 3)
        });
        documento.AggiungiEntita(linea);
        documento.AggiungiEntita(triangolo);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);

        controller.Seleziona(linea);
        controller.AssegnaSelezioneAlLayerCorrente();

        Assert.Same(destinazione, linea.Layer);
        Assert.Same(destinazione, linea.Inizio.Layer);
        Assert.Same(destinazione, linea.Fine.Layer);

        controller.Seleziona(triangolo);
        controller.AssegnaSelezioneAlLayerCorrente();

        Assert.Same(destinazione, triangolo.Layer);
        Assert.All(triangolo.Vertici, vertice => Assert.Same(destinazione, vertice.Layer));
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_SenzaSelezione_RestituisceFalseESenzaModifiche()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var punto = new Punto(1, "P", Colore.Blu, origine, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);
        var prima = controller.GetSnapshot();

        Assert.False(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(destinazione, controller.LayerCorrente);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Same(origine, punto.Layer);
        AssertSnapshotUguale(prima, controller.GetSnapshot());
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_ConSelezioneObsoleta_DeselezionaENonAssegnaNuovaEntita()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var destinazione = documento.CreaLayer("Destinazione");
        var originale = new Punto(10, "Originale", Colore.Blu, origine, 1, 2);
        documento.AggiungiEntita(originale);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(destinazione);
        Assert.True(controller.SelezionaPerId(originale.Id));
        Assert.True(documento.EliminaEntita(originale.Id));
        var sostituto = new Punto(10, "Sostituto", Colore.Rosso, origine, 4, 5);
        documento.AggiungiEntita(sostituto);

        Assert.False(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Null(controller.EntitaSelezionata);
        Assert.Same(sostituto, Assert.Single(documento.Entita));
        Assert.Same(origine, sostituto.Layer);
        var snapshot = controller.GetSnapshot();
        Assert.Null(snapshot.IdEntitaSelezionata);
        var dato = Assert.Single(snapshot.EntitaVisibili);
        Assert.Equal((10, "Sostituto", "Origine"), (dato.Id, dato.Nome, dato.NomeLayer));
    }

    [Fact]
    public void AssegnaSelezionataAlLayerCorrente_ConLayerCorrenteNascosto_AssegnaEDeseleziona()
    {
        var documento = new DocumentoCAD("Test");
        var origine = documento.CreaLayer("Origine");
        var nascosto = documento.CreaLayer("Nascosto");
        var punto = new Punto(1, "P", Colore.Blu, origine, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        controller.ImpostaLayerCorrente(origine);
        Assert.True(controller.SelezionaPerId(punto.Id));
        controller.ImpostaVisibilita(nascosto, false);
        controller.ImpostaLayerCorrente(nascosto);
        Assert.Same(punto, controller.EntitaSelezionata);

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Same(nascosto, punto.Layer);
        Assert.Null(controller.EntitaSelezionata);
        var snapshot = controller.GetSnapshot();
        Assert.Null(snapshot.IdEntitaSelezionata);
        Assert.Empty(snapshot.EntitaVisibili);
        Assert.Equal("Nascosto", snapshot.NomeLayerCorrente);
        Assert.Same(punto, Assert.Single(documento.Entita));
    }

    [Fact]
    public void IEditorController_EsponeLeOperazioniLayerSenzaTipiModelODiRendering()
    {
        var metodi = typeof(IEditorController).GetMethods();
        var attesi = new (string Nome, Type[] Parametri, Type Ritorno)[]
        {
            ("CreaLayer", new[] { typeof(string) }, typeof(bool)),
            ("ImpostaLayerCorrentePerNome", new[] { typeof(string) }, typeof(bool)),
            ("ImpostaVisibilitaLayer", new[] { typeof(string), typeof(bool) }, typeof(bool)),
            ("ImpostaColoreLayer", new[] { typeof(string), typeof(int?) }, typeof(bool)),
            ("AssegnaSelezionataAlLayerCorrente", Type.EmptyTypes, typeof(bool))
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
    public void ApiLegacyENuove_CoesistonoECondividonoLoStatoMentreIDTORestanoInvariati()
    {
        Assert.Equal(
            new[] { "ColoreArgb", "Nome", "Visibile" },
            typeof(LayerViewData).GetProperties().Select(proprieta => proprieta.Name).OrderBy(nome => nome));
        Assert.Equal(
            new[] { typeof(int?), typeof(string), typeof(bool) },
            new[] { "ColoreArgb", "Nome", "Visibile" }
                .Select(nome => typeof(LayerViewData).GetProperty(nome)!.PropertyType));
        Assert.Equal(
            new[] { "EntitaVisibili", "IdEntitaSelezionata", "Layers", "NomeLayerCorrente" },
            typeof(EditorSnapshot).GetProperties().Select(proprieta => proprieta.Name).OrderBy(nome => nome));

        var documento = new DocumentoCAD("Test");
        var controller = new EditorController(documento);
        Assert.True(controller.CreaLayer("Principale"));
        var principale = controller.LayerCorrente;
        controller.ImpostaColore(principale, Colore.Verde);
        Assert.Equal(Colore.Verde, principale.Colore);
        Assert.True(controller.ImpostaColoreLayer("principale", null));
        Assert.Null(principale.Colore);
        controller.ImpostaVisibilita(principale, false);
        Assert.False(principale.Visibile);
        Assert.True(controller.ImpostaVisibilitaLayer("PRINCIPALE", true));
        Assert.True(principale.Visibile);
        Assert.True(controller.CreaLayer("Destinazione"));
        var destinazione = controller.LayerCorrente;
        Assert.True(controller.ImpostaLayerCorrentePerNome("Principale"));
        Assert.True(controller.CreaPunto(new Coordinate2D(1, 2)));
        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.True(controller.SelezionaPerId(punto.Id));
        Assert.True(controller.ImpostaLayerCorrentePerNome("Destinazione"));
        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());
        Assert.Same(destinazione, punto.Layer);
        Assert.True(controller.ImpostaLayerCorrentePerNome("Principale"));
        Assert.Same(principale, controller.LayerCorrente);
        Assert.Same(punto, controller.EntitaSelezionata);

        controller.AssegnaSelezioneAlLayerCorrente();

        Assert.Same(principale, punto.Layer);
        Assert.Same(principale, controller.LayerCorrente);
    }

    private static void VerificaAssegnazioneFigura(
        EditorController controller,
        FiguraGeometrica figura,
        Layer origine,
        Layer destinazione,
        int[] idAttesi,
        Coordinate2D[] coordinateAttese,
        TipoEntita tipoAtteso)
    {
        Assert.Same(origine, figura.Layer);
        Assert.All(figura.Vertici, vertice => Assert.Same(origine, vertice.Layer));
        Assert.True(controller.SelezionaPerId(figura.Id));

        Assert.True(controller.AssegnaSelezionataAlLayerCorrente());

        Assert.Same(figura, controller.EntitaSelezionata);
        Assert.Same(destinazione, figura.Layer);
        Assert.All(figura.Vertici, vertice => Assert.Same(destinazione, vertice.Layer));
        Assert.Equal(idAttesi, figura.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(coordinateAttese, figura.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili, voce => voce.Id == figura.Id);
        Assert.Equal((figura.Id, tipoAtteso, "Destinazione"), (dato.Id, dato.Tipo, dato.NomeLayer));
        Assert.Equal(coordinateAttese, dato.Vertici);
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
