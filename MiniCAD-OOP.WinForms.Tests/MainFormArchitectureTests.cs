using System.Reflection;
using System.Runtime.ExceptionServices;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class MainFormArchitectureTests
{
    private const string NomeTipoDrawingToolContext =
        "MiniCAD_OOP.WinForms.Tools.DrawingToolContext";

    private static readonly Assembly AssemblaggioWinForms =
        typeof(CanvasControl).Assembly;

    private static readonly Type TipoMainForm = AssemblaggioWinForms.GetType(
        "MiniCAD_OOP.WinForms.MainForm",
        throwOnError: true)!;

    [Fact]
    public void MainForm_DipendeSoloDalContrattoIEditorController()
    {
        var costruttore = Assert.Single(TipoMainForm.GetConstructors(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        var parametri = costruttore.GetParameters();
        Assert.Single(parametri);
        Assert.Equal(typeof(IEditorController), parametri[0].ParameterType);

        var campoController = TipoMainForm.GetField(
            "controller",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(campoController);
        Assert.Equal(typeof(IEditorController), campoController!.FieldType);

        Assert.DoesNotContain(
            TipoMainForm.GetFields(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly),
            campo => campo.FieldType == typeof(EditorController));

        var tipiMembri = TipiMembri(TipoMainForm)
            .SelectMany(EspandiTipi)
            .ToArray();
        Assert.DoesNotContain(tipiMembri, tipo => tipo == typeof(EditorController));
        Assert.DoesNotContain(
            tipiMembri,
            tipo => tipo.Namespace == "MiniCAD_OOP.Models");
    }

    [Fact]
    public void MainForm_CondivideLaStessaIstanzaControllerConCanvasEBarraLayer()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot());
            using var form = CreaMainForm(controller);

            var canvas = LeggiCampo<CanvasControl>(form, "canvas");
            var barraLayer = LeggiCampoOggetto(form, "barraLayer");

            Assert.Same(controller, LeggiCampoOggetto(form, "controller"));
            Assert.Same(controller, LeggiCampoOggetto(canvas, "controller"));
            Assert.Same(controller, LeggiCampoOggetto(barraLayer, "controller"));
        });
    }

    [Fact]
    public void MainForm_PulsantiEliminaESpostaSeguonoIdSelezionata()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(idSelezionata: 1));
            using var form = CreaMainForm(controller);
            var elimina = LeggiCampo<ToolStripButton>(form, "eliminaButton");
            var sposta = LeggiCampo<ToolStripButton>(form, "spostaButton");

            Assert.True(elimina.Enabled);
            Assert.True(sposta.Enabled);

            controller.CambiaSnapshot(CreaSnapshot(idSelezionata: null));
            Assert.False(elimina.Enabled);
            Assert.False(sposta.Enabled);

            controller.CambiaSnapshot(CreaSnapshot(idSelezionata: 7));
            Assert.True(elimina.Enabled);
            Assert.True(sposta.Enabled);
        });
    }

    [Fact]
    public void MainForm_MostraLeMisureDellEntitaSelezionata()
    {
        EseguiSuSta(() =>
        {
            var controller = CreaControllerDimostrativo();
            using var form = CreaMainForm(controller);
            var metriche = LeggiCampo<ToolStripStatusLabel>(form, "metricheLabel");
            Assert.Equal(string.Empty, metriche.Text);

            controller.SelezionaPerId(6);
            Assert.Equal("Area: 18   Perimetro: 18", metriche.Text);

            controller.SelezionaPerId(4);
            Assert.Equal("Lunghezza: 5", metriche.Text);

            controller.SelezionaPerId(1);
            Assert.Equal(string.Empty, metriche.Text);

            controller.SelezionaPerId(null);
            Assert.Equal(string.Empty, metriche.Text);
        });
    }

    [Fact]
    public void MainForm_PulsantiCreazioneSeguonoVisibilitaLayerCorrente()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(layerVisibile: true));
            using var form = CreaMainForm(controller);
            var pulsantiCreazione = LeggiPulsantiCreazione(form);

            Assert.All(pulsantiCreazione.Values, pulsante => Assert.True(pulsante.Enabled));

            controller.CambiaSnapshot(CreaSnapshot(layerVisibile: false));
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.False(pulsante.Enabled));

            controller.CambiaSnapshot(CreaSnapshot(layerVisibile: true));
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.True(pulsante.Enabled));

            var senzaLayerCorrente = new EditorSnapshot(
                Array.Empty<EntitaViewData>(),
                new[] { new LayerViewData("Principale", true, null) },
                null,
                null);
            controller.CambiaSnapshot(senzaLayerCorrente);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.False(pulsante.Enabled));

            var layerCorrenteNonTrovato = new EditorSnapshot(
                Array.Empty<EntitaViewData>(),
                new[] { new LayerViewData("Principale", true, null) },
                "Mancante",
                null);
            controller.CambiaSnapshot(layerCorrenteNonTrovato);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.False(pulsante.Enabled));

            var altroLayerVisibile = new EditorSnapshot(
                Array.Empty<EntitaViewData>(),
                new[]
                {
                    new LayerViewData("Principale", false, null),
                    new LayerViewData("Figure", true, null)
                },
                "Figure",
                null);
            controller.CambiaSnapshot(altroLayerVisibile);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.True(pulsante.Enabled));
        });
    }

    [Fact]
    public void MainForm_LayerNascostoAttivaSelezioneSenzaCambiRidondanti()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(layerVisibile: true));
            using var form = CreaMainForm(controller);
            var canvas = LeggiCampo<CanvasControl>(form, "canvas");
            var selezione = LeggiCampo<ToolStripButton>(form, "selezioneButton");
            var punto = LeggiCampo<ToolStripButton>(form, "puntoButton");
            var pulsantiCreazione = LeggiPulsantiCreazione(form);
            var strumentoPunto = LeggiCampoOggetto(form, "strumentoPunto");
            var strumentoSelezione = LeggiCampoOggetto(form, "strumentoSelezione");

            Assert.Same(strumentoPunto, LeggiStrumentoAttivo(canvas));
            Assert.True(punto.Checked);
            Assert.False(selezione.Checked);

            var stati = new List<string>();
            canvas.StatusChanged += stati.Add;

            controller.CambiaSnapshot(CreaSnapshot(layerVisibile: false));

            Assert.Same(strumentoSelezione, LeggiStrumentoAttivo(canvas));
            Assert.True(selezione.Checked);
            Assert.False(punto.Checked);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.False(pulsante.Enabled));
            Assert.Equal(new[] { "Strumento attivo." }, stati);

            var strumentoDopoPrimoCambio = LeggiStrumentoAttivo(canvas);
            controller.CambiaSnapshot(CreaSnapshot(layerVisibile: false));
            controller.EmettiSnapshot();

            Assert.Same(strumentoDopoPrimoCambio, LeggiStrumentoAttivo(canvas));
            Assert.Single(stati);

            controller.CambiaSnapshot(CreaSnapshot(layerVisibile: true));

            Assert.Same(strumentoDopoPrimoCambio, LeggiStrumentoAttivo(canvas));
            Assert.True(selezione.Checked);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.True(pulsante.Enabled));
        });
    }

    [Fact]
    public void MainForm_AvvioConLayerNascosto_IniziaConSelezione()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(layerVisibile: false));
            using var form = CreaMainForm(controller);
            var canvas = LeggiCampo<CanvasControl>(form, "canvas");
            var selezione = LeggiCampo<ToolStripButton>(form, "selezioneButton");
            var punto = LeggiCampo<ToolStripButton>(form, "puntoButton");
            var pulsantiCreazione = LeggiPulsantiCreazione(form);

            Assert.Same(
                LeggiCampoOggetto(form, "strumentoSelezione"),
                LeggiStrumentoAttivo(canvas));
            Assert.True(selezione.Checked);
            Assert.False(punto.Checked);
            Assert.All(pulsantiCreazione.Values, pulsante => Assert.False(pulsante.Enabled));
        });
    }

    [Fact]
    public void MainForm_DisposeRimuoveSottoscrizioneStatoCambiato()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot());
            var form = CreaMainForm(controller);

            Assert.Equal(3, controller.IscrittiStatoCambiato);
            Assert.Equal(1, controller.IscrittiMessaggio);

            form.Dispose();

            Assert.Equal(0, controller.IscrittiStatoCambiato);
            Assert.Equal(0, controller.IscrittiMessaggio);
            controller.EmettiSnapshot();
        });
    }

    [Fact]
    public void EditorComposition_RestituisceControllerFunzionante()
    {
        var controller = CreaControllerDimostrativo();

        var iniziale = controller.GetSnapshot();
        Assert.NotNull(iniziale);
        Assert.Equal(7, iniziale.EntitaVisibili.Count);

        Assert.True(controller.SelezionaPerId(4));
        Assert.Equal(4, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.True(controller.CreaPunto(new Coordinate2D(10, 10)));
        Assert.Equal(8, controller.GetSnapshot().EntitaVisibili.Count);
    }

    [Fact]
    public void EditorComposition_DocumentoDimostrativoMantieneContenuto()
    {
        var controller = CreaControllerDimostrativo();
        var snapshot = controller.GetSnapshot();

        Assert.Equal(2, snapshot.Layers.Count);
        Assert.Equal("Principale", snapshot.Layers[0].Nome);
        Assert.True(snapshot.Layers[0].Visibile);
        Assert.Null(snapshot.Layers[0].ColoreArgb);
        Assert.Equal("Figure", snapshot.Layers[1].Nome);
        Assert.True(snapshot.Layers[1].Visibile);
        Assert.Null(snapshot.Layers[1].ColoreArgb);
        Assert.Equal("Principale", snapshot.NomeLayerCorrente);
        Assert.Null(snapshot.IdEntitaSelezionata);

        var attese = new[]
        {
            new EntitaAttesa(
                1,
                "Inizio",
                TipoEntita.Punto,
                unchecked((int)0xFF0000FF),
                "Principale",
                new[] { new Coordinate2D(-6, 0) }),
            new EntitaAttesa(
                2,
                "Fine",
                TipoEntita.Punto,
                unchecked((int)0xFF0000FF),
                "Principale",
                new[] { new Coordinate2D(-3, 4) }),
            new EntitaAttesa(
                3,
                "Riferimento",
                TipoEntita.Punto,
                unchecked((int)0xFF008000),
                "Principale",
                new[] { new Coordinate2D(-4, 1) }),
            new EntitaAttesa(
                4,
                "Segmento",
                TipoEntita.Linea,
                unchecked((int)0xFFFF0000),
                "Principale",
                new[]
                {
                    new Coordinate2D(-6, 0),
                    new Coordinate2D(-3, 4)
                }),
            new EntitaAttesa(
                5,
                "Triangolo",
                TipoEntita.Triangolo,
                unchecked((int)0xFFFFD700),
                "Figure",
                new[]
                {
                    new Coordinate2D(0, 0),
                    new Coordinate2D(4, 0),
                    new Coordinate2D(0, 3)
                }),
            new EntitaAttesa(
                6,
                "Rettangolo",
                TipoEntita.Rettangolo,
                unchecked((int)0xFF00FFFF),
                "Figure",
                new[]
                {
                    new Coordinate2D(7, 0),
                    new Coordinate2D(13, 0),
                    new Coordinate2D(13, 3),
                    new Coordinate2D(7, 3)
                }),
            new EntitaAttesa(
                7,
                "Quadrato",
                TipoEntita.Quadrato,
                unchecked((int)0xFFFF00FF),
                "Figure",
                new[]
                {
                    new Coordinate2D(16, 0),
                    new Coordinate2D(18, 0),
                    new Coordinate2D(18, 2),
                    new Coordinate2D(16, 2)
                })
        };

        Assert.Equal(attese.Length, snapshot.EntitaVisibili.Count);
        for (var indice = 0; indice < attese.Length; indice++)
        {
            var attesa = attese[indice];
            var entita = snapshot.EntitaVisibili[indice];
            Assert.Equal(attesa.Id, entita.Id);
            Assert.Equal(attesa.Nome, entita.Nome);
            Assert.Equal(attesa.Tipo, entita.Tipo);
            Assert.Equal(attesa.ColoreArgb, entita.ColoreArgb);
            Assert.Equal(attesa.NomeLayer, entita.NomeLayer);
            Assert.Equal(attesa.Vertici, entita.Vertici);
        }
    }

    [Fact]
    public void DrawingToolContext_NonEsistePiuNellAssemblyDiProduzione()
    {
        Assert.Null(AssemblaggioWinForms.GetType(
            NomeTipoDrawingToolContext,
            throwOnError: false));
        Assert.DoesNotContain(
            AssemblaggioWinForms.GetTypes(),
            tipo => tipo.Name == "DrawingToolContext");
    }

    [Fact]
    public void Strumenti_NonDipendonoDaDrawingToolContext()
    {
        var nomiStrumenti = new[]
        {
            "PointTool",
            "LineTool",
            "RectangleTool",
            "SquareTool",
            "TriangleTool",
            "SelectionTool",
            "MoveTool"
        };

        foreach (var nome in nomiStrumenti)
        {
            var tipo = AssemblaggioWinForms.GetType(
                $"MiniCAD_OOP.WinForms.Tools.{nome}",
                throwOnError: true)!;
            var costruttore = Assert.Single(tipo.GetConstructors());
            var parametri = costruttore.GetParameters();
            Assert.Contains(
                parametri,
                parametro => parametro.ParameterType == typeof(IEditorController));
            Assert.DoesNotContain(
                parametri,
                parametro => parametro.ParameterType.FullName
                    == NomeTipoDrawingToolContext);

            var tipiMembri = TipiMembri(tipo)
                .SelectMany(EspandiTipi)
                .ToArray();
            Assert.DoesNotContain(
                tipiMembri,
                t => t.FullName == NomeTipoDrawingToolContext);
        }
    }

    private static Form CreaMainForm(IEditorController controller)
    {
        var costruttore = Assert.Single(TipoMainForm.GetConstructors(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        return Assert.IsAssignableFrom<Form>(
            costruttore.Invoke(new object[] { controller }));
    }

    private static IEditorController CreaControllerDimostrativo()
    {
        var tipo = AssemblaggioWinForms.GetType(
            "MiniCAD_OOP.WinForms.EditorComposition",
            throwOnError: true)!;
        var metodo = Assert.Single(
            tipo.GetMethods(
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
            candidato => candidato.Name == "CreaController");

        Assert.Equal(typeof(IEditorController), metodo.ReturnType);
        Assert.Empty(metodo.GetParameters());
        return Assert.IsAssignableFrom<IEditorController>(
            metodo.Invoke(null, null));
    }

    private static Dictionary<string, ToolStripButton> LeggiPulsantiCreazione(
        Form form)
    {
        return new Dictionary<string, ToolStripButton>
        {
            ["Punto"] = LeggiCampo<ToolStripButton>(form, "puntoButton"),
            ["Linea"] = LeggiCampo<ToolStripButton>(form, "lineaButton"),
            ["Rettangolo"] = LeggiCampo<ToolStripButton>(form, "rettangoloButton"),
            ["Quadrato"] = LeggiCampo<ToolStripButton>(form, "quadratoButton"),
            ["Triangolo"] = LeggiCampo<ToolStripButton>(form, "triangoloButton")
        };
    }

    private static T LeggiCampo<T>(object oggetto, string nome)
    {
        return Assert.IsType<T>(LeggiCampoOggetto(oggetto, nome));
    }

    private static object LeggiCampoOggetto(object oggetto, string nome)
    {
        var campo = oggetto.GetType().GetField(
            nome,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(campo);
        var valore = campo!.GetValue(oggetto);
        Assert.NotNull(valore);
        return valore!;
    }

    private static IDrawingTool? LeggiStrumentoAttivo(CanvasControl canvas)
    {
        var campo = typeof(CanvasControl).GetField(
            "strumentoAttivo",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campo);
        return (IDrawingTool?)campo!.GetValue(canvas);
    }

    private static IEnumerable<Type> TipiMembri(Type tipo)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        foreach (var campo in tipo.GetFields(flags))
        {
            yield return campo.FieldType;
        }

        foreach (var proprieta in tipo.GetProperties(flags))
        {
            yield return proprieta.PropertyType;
        }

        foreach (var evento in tipo.GetEvents(flags))
        {
            yield return evento.EventHandlerType!;
        }

        foreach (var costruttore in tipo.GetConstructors(flags))
        {
            foreach (var parametro in costruttore.GetParameters())
            {
                yield return parametro.ParameterType;
            }
        }

        foreach (var metodo in tipo.GetMethods(flags))
        {
            yield return metodo.ReturnType;
            foreach (var parametro in metodo.GetParameters())
            {
                yield return parametro.ParameterType;
            }
        }

        foreach (var annidato in tipo.GetNestedTypes(
            BindingFlags.Public | BindingFlags.NonPublic))
        {
            yield return annidato;
            foreach (var tipoInterno in TipiMembri(annidato))
            {
                yield return tipoInterno;
            }
        }
    }

    private static IEnumerable<Type> EspandiTipi(Type tipo)
    {
        yield return tipo;

        if (tipo.HasElementType)
        {
            foreach (var interno in EspandiTipi(tipo.GetElementType()!))
            {
                yield return interno;
            }
        }

        if (tipo.IsGenericType)
        {
            foreach (var argomento in tipo.GetGenericArguments())
            {
                foreach (var interno in EspandiTipi(argomento))
                {
                    yield return interno;
                }
            }
        }
    }

    private static EditorSnapshot CreaSnapshot(
        bool layerVisibile = true,
        int? idSelezionata = null)
    {
        return new EditorSnapshot(
            Array.Empty<EntitaViewData>(),
            new[] { new LayerViewData("Principale", layerVisibile, null) },
            "Principale",
            idSelezionata);
    }

    private static void EseguiSuSta(Action azione)
    {
        Exception? errore = null;
        var thread = new Thread(() =>
        {
            try
            {
                azione();
            }
            catch (Exception eccezione)
            {
                errore = eccezione;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (errore is not null)
        {
            ExceptionDispatchInfo.Capture(errore).Throw();
        }
    }

    private sealed record EntitaAttesa(
        int Id,
        string Nome,
        TipoEntita Tipo,
        int ColoreArgb,
        string NomeLayer,
        Coordinate2D[] Vertici);

    private sealed class FakeController : IEditorController
    {
        private Action<EditorSnapshot>? statoCambiato;
        private Action<string>? messaggio;

        public FakeController(EditorSnapshot snapshot)
        {
            Snapshot = snapshot;
        }

        public event Action<EditorSnapshot>? StatoCambiato
        {
            add => statoCambiato += value;
            remove => statoCambiato -= value;
        }

        public event Action<string>? Messaggio
        {
            add => messaggio += value;
            remove => messaggio -= value;
        }

        public EditorSnapshot Snapshot { get; private set; }

        public int IscrittiStatoCambiato =>
            statoCambiato?.GetInvocationList().Length ?? 0;

        public int IscrittiMessaggio =>
            messaggio?.GetInvocationList().Length ?? 0;

        public EditorSnapshot GetSnapshot() => Snapshot;

        public void CambiaSnapshot(EditorSnapshot snapshot)
        {
            Snapshot = snapshot;
            statoCambiato?.Invoke(snapshot);
        }

        public void EmettiSnapshot()
        {
            statoCambiato?.Invoke(Snapshot);
        }

        public bool CreaPunto(Coordinate2D posizione) =>
            throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) =>
            throw new NotSupportedException();

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool SelezionaPerId(int? idEntita) =>
            throw new NotSupportedException();

        public bool SpostaSelezionata(double deltaX, double deltaY) =>
            throw new NotSupportedException();

        public bool EliminaSelezionata() =>
            throw new NotSupportedException();

        public bool CreaLayer(string nome) =>
            throw new NotSupportedException();

        public bool ImpostaLayerCorrentePerNome(string nomeLayer) =>
            throw new NotSupportedException();

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile) =>
            throw new NotSupportedException();

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb) =>
            throw new NotSupportedException();

        public bool AssegnaSelezionataAlLayerCorrente() =>
            throw new NotSupportedException();
    }
}
