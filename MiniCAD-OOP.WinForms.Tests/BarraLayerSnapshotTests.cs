using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tests;

public sealed class BarraLayerSnapshotTests
{
    [Fact]
    public void Costruzione_CaricaSnapshotEColonneSenzaEventiLegacy()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(
                new[]
                {
                    new LayerViewData("Principale", true, null),
                    new LayerViewData("Secondo", true, unchecked((int)0xFFFF0000))
                },
                "Principale",
                null));
            using var barra = CreaBarra(controller);
            var layerCombo = Campo<ToolStripComboBox>(barra, "layerCombo");
            var visibileButton = Campo<ToolStripButton>(barra, "visibileButton");
            var coloreCombo = Campo<ToolStripComboBox>(barra, "coloreCombo");
            var assegnaButton = Campo<ToolStripButton>(barra, "assegnaButton");

            Assert.Equal(1, controller.GetSnapshotCalls);
            Assert.Equal(
                new[] { "Principale", "Secondo" },
                layerCombo.Items.Cast<object>().Select(elemento => elemento.ToString()));
            Assert.Equal("Principale", layerCombo.SelectedItem);
            Assert.True(visibileButton.Checked);
            Assert.Equal(
                new[] { "Dall'oggetto", "Nero", "Rosso", "Verde", "Blu", "Giallo", "Magenta", "Ciano" },
                coloreCombo.Items.Cast<object>().Select(elemento => elemento.ToString()));
            Assert.Equal("Dall'oggetto", coloreCombo.SelectedItem);
            Assert.False(assegnaButton.Enabled);
            Assert.Empty(controller.Operazioni);
            var tipoBarra = typeof(CanvasControl).Assembly.GetType(
                "MiniCAD_OOP.WinForms.BarraLayer",
                throwOnError: true)!;
            Assert.Equal(typeof(IEditorController), tipoBarra.GetField(
                "controller",
                BindingFlags.Instance | BindingFlags.NonPublic)!.FieldType);
            Assert.Equal(typeof(IEditorController), tipoBarra.GetConstructors().Single()
                .GetParameters().Single().ParameterType);
        });
    }

    [Fact]
    public void StatoCambiato_AggiornaDaSnapshotSenzaNuovoGetSnapshot()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(
                new[] { new LayerViewData("Principale", true, null) },
                "Principale",
                null));
            using var barra = CreaBarra(controller);
            var layerCombo = Campo<ToolStripComboBox>(barra, "layerCombo");
            var visibileButton = Campo<ToolStripButton>(barra, "visibileButton");
            var coloreCombo = Campo<ToolStripComboBox>(barra, "coloreCombo");
            var assegnaButton = Campo<ToolStripButton>(barra, "assegnaButton");

            controller.Pubblica(CreaSnapshot(
                new[]
                {
                    new LayerViewData("Principale", true, null),
                    new LayerViewData("Secondo", true, unchecked((int)0xFFFF0000))
                },
                "Secondo",
                7));

            Assert.Equal(1, controller.GetSnapshotCalls);
            Assert.Equal(2, layerCombo.Items.Count);
            Assert.Equal("Secondo", layerCombo.SelectedItem);
            Assert.True(visibileButton.Checked);
            Assert.Equal("Rosso", coloreCombo.SelectedItem);
            Assert.True(assegnaButton.Enabled);

            controller.Pubblica(CreaSnapshot(
                new[] { new LayerViewData("Principale", false, 0x123456) },
                "Principale",
                8));

            Assert.Equal(1, controller.GetSnapshotCalls);
            Assert.Equal("Principale", layerCombo.SelectedItem);
            Assert.False(visibileButton.Checked);
            Assert.Equal(-1, coloreCombo.SelectedIndex);
            Assert.True(assegnaButton.Enabled);

            controller.Pubblica(CreaSnapshot(
                new[] { new LayerViewData("Principale", true, null) },
                "Inesistente",
                null));

            Assert.Equal(1, controller.GetSnapshotCalls);
            Assert.Equal(-1, layerCombo.SelectedIndex);
            Assert.False(visibileButton.Checked);
            Assert.Equal(-1, coloreCombo.SelectedIndex);
            Assert.False(assegnaButton.Enabled);

            controller.Pubblica(CreaSnapshot(Array.Empty<LayerViewData>(), null, null));

            Assert.Empty(layerCombo.Items);
            Assert.Equal(-1, layerCombo.SelectedIndex);
            Assert.False(visibileButton.Checked);
            Assert.Equal(-1, coloreCombo.SelectedIndex);
            Assert.False(assegnaButton.Enabled);
        });
    }

    [Fact]
    public void Comandi_UsanoSoloOperazioniDelContratto()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(
                new[]
                {
                    new LayerViewData("Principale", true, null),
                    new LayerViewData("Secondo", true, null)
                },
                "Principale",
                4));
            using var barra = CreaBarra(controller);
            var layerCombo = Campo<ToolStripComboBox>(barra, "layerCombo");
            var visibileButton = Campo<ToolStripButton>(barra, "visibileButton");
            var coloreCombo = Campo<ToolStripComboBox>(barra, "coloreCombo");
            var assegnaButton = Campo<ToolStripButton>(barra, "assegnaButton");
            var nomeText = Campo<ToolStripTextBox>(barra, "nomeText");
            var nuovoButton = barra.Items.OfType<ToolStripButton>()
                .Single(bottone => bottone.Text == "Nuovo layer");

            Assert.Empty(controller.Operazioni);

            layerCombo.SelectedItem = "Secondo";
            Assert.Equal("ImpostaLayerCorrentePerNome", controller.UltimaOperazione);
            Assert.Equal("Secondo", controller.UltimoNomeLayer);
            Assert.Single(controller.Operazioni);

            controller.Pubblica(CreaSnapshot(
                new[]
                {
                    new LayerViewData("Principale", true, null),
                    new LayerViewData("Secondo", true, null)
                },
                "Secondo",
                4));

            visibileButton.Checked = false;
            Assert.Equal("ImpostaVisibilitaLayer", controller.UltimaOperazione);
            Assert.Equal("Secondo", controller.UltimoNomeLayer);
            Assert.False(controller.UltimaVisibilita);

            coloreCombo.SelectedItem = "Rosso";
            Assert.Equal("ImpostaColoreLayer", controller.UltimaOperazione);
            Assert.Equal("Secondo", controller.UltimoNomeLayer);
            Assert.Equal(unchecked((int)0xFFFF0000), controller.UltimoColoreArgb);
            Assert.Equal(1, controller.ChiamateImpostaColore);

            coloreCombo.SelectedItem = "Dall'oggetto";
            Assert.Equal(2, controller.ChiamateImpostaColore);
            Assert.Null(controller.UltimoColoreArgb);

            assegnaButton.PerformClick();
            Assert.Equal(1, controller.ChiamateAssegna);

            nomeText.Text = "Quote";
            nuovoButton.PerformClick();
            Assert.Equal("CreaLayer", controller.UltimaOperazione);
            Assert.Equal("Quote", controller.UltimoNomeLayer);
            Assert.Equal(string.Empty, nomeText.Text);
        });
    }

    [Fact]
    public void SnapshotSenzaLayer_ComandiNonChiamanoIlController()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(
                Array.Empty<LayerViewData>(),
                null,
                null));
            using var barra = CreaBarra(controller);
            var visibileButton = Campo<ToolStripButton>(barra, "visibileButton");
            var coloreCombo = Campo<ToolStripComboBox>(barra, "coloreCombo");
            var assegnaButton = Campo<ToolStripButton>(barra, "assegnaButton");

            visibileButton.Checked = true;
            coloreCombo.SelectedItem = "Rosso";
            assegnaButton.PerformClick();

            Assert.Empty(controller.Operazioni);
            Assert.False(assegnaButton.Enabled);
        });
    }

    [Fact]
    public void Dispose_RimuoveSottoscrizioneAStatoCambiato()
    {
        EseguiSuSta(() =>
        {
            var controller = new FakeController(CreaSnapshot(
                new[] { new LayerViewData("Principale", true, null) },
                "Principale",
                null));
            var barra = CreaBarra(controller);
            var layerCombo = Campo<ToolStripComboBox>(barra, "layerCombo");
            var assegnaButton = Campo<ToolStripButton>(barra, "assegnaButton");

            controller.Pubblica(CreaSnapshot(
                new[]
                {
                    new LayerViewData("Principale", true, null),
                    new LayerViewData("Secondo", true, null)
                },
                "Secondo",
                5));

            Assert.True(controller.HaSottoscrittoriStatoCambiato);
            Assert.Equal(2, layerCombo.Items.Count);
            Assert.Equal("Secondo", layerCombo.SelectedItem);
            Assert.True(assegnaButton.Enabled);

            barra.Dispose();

            Assert.False(controller.HaSottoscrittoriStatoCambiato);
            controller.Pubblica(CreaSnapshot(
                new[] { new LayerViewData("Terzo", false, null) },
                "Terzo",
                null));

            Assert.True(controller.CreaLayer("Dopo"));
            Assert.Equal("Dopo", controller.UltimoNomeLayer);
            Assert.Equal("CreaLayer", controller.UltimaOperazione);
        });
    }

    private static EditorSnapshot CreaSnapshot(
        IEnumerable<LayerViewData> layers,
        string? nomeLayerCorrente,
        int? idEntitaSelezionata) =>
        new(Array.Empty<EntitaViewData>(), layers, nomeLayerCorrente, idEntitaSelezionata);

    private static ToolStrip CreaBarra(IEditorController controller)
    {
        var tipo = typeof(CanvasControl).Assembly.GetType(
            "MiniCAD_OOP.WinForms.BarraLayer",
            throwOnError: true)!;
        return (ToolStrip)Activator.CreateInstance(tipo, new object[] { controller })!;
    }

    private static T Campo<T>(object oggetto, string nome) where T : class
    {
        var campo = oggetto.GetType().GetField(
            nome,
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (T)campo.GetValue(oggetto)!;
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

    private sealed class FakeController : IEditorController
    {
        private EditorSnapshot snapshot;

        public FakeController(EditorSnapshot snapshot)
        {
            this.snapshot = snapshot;
        }

        public event Action<EditorSnapshot>? StatoCambiato;

        public event Action<string>? Messaggio
        {
            add { }
            remove { }
        }

        public int GetSnapshotCalls { get; private set; }

        public bool HaSottoscrittoriStatoCambiato => StatoCambiato is not null;

        public List<string> Operazioni { get; } = new();

        public string? UltimaOperazione { get; private set; }

        public string? UltimoNomeLayer { get; private set; }

        public bool? UltimaVisibilita { get; private set; }

        public int? UltimoColoreArgb { get; private set; }

        public int ChiamateImpostaColore { get; private set; }

        public int ChiamateAssegna { get; private set; }

        public bool EsitoCreaLayer { get; set; } = true;

        public EditorSnapshot GetSnapshot()
        {
            GetSnapshotCalls++;
            return snapshot;
        }

        public void Pubblica(EditorSnapshot nuovoSnapshot)
        {
            snapshot = nuovoSnapshot;
            StatoCambiato?.Invoke(nuovoSnapshot);
        }

        public bool CreaPunto(Coordinate2D posizione) => Registra("CreaPunto");

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) => Registra("CreaLinea");

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) => Registra("CreaTriangolo");

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) => Registra("CreaRettangolo");

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) => Registra("CreaQuadrato");

        public bool SelezionaPerId(int? idEntita) => Registra("SelezionaPerId");

        public bool SpostaSelezionata(double deltaX, double deltaY) => Registra("SpostaSelezionata");

        public bool EliminaSelezionata() => Registra("EliminaSelezionata");

        public bool CreaLayer(string nome)
        {
            UltimaOperazione = "CreaLayer";
            UltimoNomeLayer = nome;
            Operazioni.Add(UltimaOperazione);
            return EsitoCreaLayer;
        }

        public bool ImpostaLayerCorrentePerNome(string nomeLayer)
        {
            UltimaOperazione = "ImpostaLayerCorrentePerNome";
            UltimoNomeLayer = nomeLayer;
            Operazioni.Add(UltimaOperazione);
            return true;
        }

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile)
        {
            UltimaOperazione = "ImpostaVisibilitaLayer";
            UltimoNomeLayer = nomeLayer;
            UltimaVisibilita = visibile;
            Operazioni.Add(UltimaOperazione);
            return true;
        }

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb)
        {
            UltimaOperazione = "ImpostaColoreLayer";
            UltimoNomeLayer = nomeLayer;
            UltimoColoreArgb = coloreArgb;
            ChiamateImpostaColore++;
            Operazioni.Add(UltimaOperazione);
            return true;
        }

        public bool AssegnaSelezionataAlLayerCorrente()
        {
            UltimaOperazione = "AssegnaSelezionataAlLayerCorrente";
            ChiamateAssegna++;
            Operazioni.Add(UltimaOperazione);
            return true;
        }

        private bool Registra(string operazione)
        {
            UltimaOperazione = operazione;
            Operazioni.Add(operazione);
            return true;
        }
    }
}
