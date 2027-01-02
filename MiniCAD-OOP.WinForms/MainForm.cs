using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms;

internal sealed class MainForm : Form
{
    private readonly IEditorController controller;
    private readonly BarraLayer barraLayer;
    private readonly CanvasControl canvas;
    private readonly ToolStripButton puntoButton;
    private readonly ToolStripButton lineaButton;
    private readonly ToolStripButton rettangoloButton;
    private readonly ToolStripButton quadratoButton;
    private readonly ToolStripButton triangoloButton;
    private readonly ToolStripButton selezioneButton;
    private readonly ToolStripButton spostaButton;
    private readonly ToolStripButton eliminaButton;
    private readonly ToolStripButton[] pulsantiCreazione;
    private readonly ToolStripStatusLabel statoLabel;
    private readonly ToolStripStatusLabel metricheLabel;
    private readonly PointTool strumentoPunto;
    private readonly LineTool strumentoLinea;
    private readonly RectangleTool strumentoRettangolo;
    private readonly SquareTool strumentoQuadrato;
    private readonly TriangleTool strumentoTriangolo;
    private readonly SelectionTool strumentoSelezione;
    private bool strumentoSelezioneAttivo;

    public MainForm(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;

        Text = "MiniCAD-OOP";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 700);

        strumentoPunto = new PointTool(controller);
        strumentoLinea = new LineTool(controller);
        strumentoRettangolo = new RectangleTool(controller);
        strumentoQuadrato = new SquareTool(controller);
        strumentoTriangolo = new TriangleTool(controller);

        statoLabel = new ToolStripStatusLabel("Pronto.");
        metricheLabel = new ToolStripStatusLabel();
        canvas = new CanvasControl(controller);
        canvas.StatusChanged += messaggio => statoLabel.Text = messaggio;
        strumentoSelezione = new SelectionTool(
            controller,
            coordinate => canvas.WorldToScreen(coordinate.X, coordinate.Y));

        selezioneButton = new ToolStripButton("Selezione") { CheckOnClick = false };
        spostaButton = new ToolStripButton("Sposta") { Enabled = false };
        eliminaButton = new ToolStripButton("Elimina") { Enabled = false };
        puntoButton = new ToolStripButton("Punto") { CheckOnClick = false };
        lineaButton = new ToolStripButton("Linea") { CheckOnClick = false };
        rettangoloButton = new ToolStripButton("Rettangolo") { CheckOnClick = false };
        quadratoButton = new ToolStripButton("Quadrato") { CheckOnClick = false };
        triangoloButton = new ToolStripButton("Triangolo") { CheckOnClick = false };
        pulsantiCreazione = new[]
        {
            puntoButton,
            lineaButton,
            rettangoloButton,
            quadratoButton,
            triangoloButton
        };

        selezioneButton.Click += (_, _) => AttivaStrumentoSelezione();
        spostaButton.Click += (_, _) => AttivaStrumentoSposta();
        eliminaButton.Click += (_, _) => EliminaEntitaSelezionata();
        puntoButton.Click += (_, _) => AttivaStrumentoPunto();
        lineaButton.Click += (_, _) => AttivaStrumentoLinea();
        rettangoloButton.Click += (_, _) => AttivaStrumentoRettangolo();
        quadratoButton.Click += (_, _) => AttivaStrumentoQuadrato();
        triangoloButton.Click += (_, _) => AttivaStrumentoTriangolo();

        var barraStrumenti = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Dock = DockStyle.Top
        };
        barraStrumenti.Items.AddRange(new ToolStripItem[]
        {
            selezioneButton,
            spostaButton,
            eliminaButton,
            new ToolStripSeparator(),
            puntoButton,
            lineaButton,
            rettangoloButton,
            quadratoButton,
            triangoloButton
        });

        barraLayer = new BarraLayer(controller);

        var barraStato = new StatusStrip { Dock = DockStyle.Bottom };
        barraStato.Items.Add(statoLabel);
        barraStato.Items.Add(metricheLabel);

        Controls.Add(canvas);
        Controls.Add(barraStato);
        Controls.Add(barraLayer);
        Controls.Add(barraStrumenti);

        controller.StatoCambiato += AggiornaStato;

        var snapshotIniziale = controller.GetSnapshot();
        AggiornaStato(snapshotIniziale);
        if (LayerCorrenteVisibile(snapshotIniziale))
        {
            AttivaStrumentoPunto();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Mentre si scrive il nome di un layer, Canc deve cancellare il testo
        if (barraLayer.StaScrivendo)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (keyData == Keys.Escape)
        {
            canvas.AnnullaOperazione();
            return true;
        }

        if (keyData == Keys.Delete)
        {
            EliminaEntitaSelezionata();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                controller.StatoCambiato -= AggiornaStato;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    private void AggiornaStato(EditorSnapshot snapshot)
    {
        var haSelezione = snapshot.IdEntitaSelezionata != null;
        eliminaButton.Enabled = haSelezione;
        spostaButton.Enabled = haSelezione;
        metricheLabel.Text = TestoMetriche(snapshot);

        var layerVisibile = LayerCorrenteVisibile(snapshot);
        foreach (var pulsante in pulsantiCreazione)
        {
            pulsante.Enabled = layerVisibile;
        }

        if (!layerVisibile && !strumentoSelezioneAttivo)
        {
            AttivaStrumentoSelezione();
        }
    }

    private static string TestoMetriche(EditorSnapshot snapshot)
    {
        var selezionata = snapshot.EntitaVisibili
            .FirstOrDefault(entita => entita.Id == snapshot.IdEntitaSelezionata);

        return selezionata switch
        {
            { Area: { } area, Perimetro: { } perimetro } =>
                $"Area: {area:0.##}   Perimetro: {perimetro:0.##}",
            { Lunghezza: { } lunghezza } => $"Lunghezza: {lunghezza:0.##}",
            _ => string.Empty
        };
    }

    private static bool LayerCorrenteVisibile(EditorSnapshot snapshot)
    {
        if (snapshot.NomeLayerCorrente is not { } nome)
        {
            return false;
        }

        foreach (var layer in snapshot.Layers)
        {
            if (string.Equals(layer.Nome, nome, StringComparison.OrdinalIgnoreCase))
            {
                return layer.Visibile;
            }
        }

        return false;
    }

    private void EliminaEntitaSelezionata()
    {
        canvas.EliminaEntitaSelezionata();
    }

    private void AttivaStrumentoPunto()
    {
        canvas.UsaStrumento(strumentoPunto);
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = false;
        puntoButton.Checked = true;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }

    private void AttivaStrumentoLinea()
    {
        canvas.UsaStrumento(strumentoLinea);
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = false;
        puntoButton.Checked = false;
        lineaButton.Checked = true;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }

    private void AttivaStrumentoRettangolo()
    {
        canvas.UsaStrumento(strumentoRettangolo);
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = false;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = true;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }

    private void AttivaStrumentoQuadrato()
    {
        canvas.UsaStrumento(strumentoQuadrato);
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = false;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = true;
        triangoloButton.Checked = false;
    }

    private void AttivaStrumentoTriangolo()
    {
        canvas.UsaStrumento(strumentoTriangolo);
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = false;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = true;
    }

    private void AttivaStrumentoSelezione()
    {
        if (strumentoSelezioneAttivo)
        {
            return;
        }

        canvas.UsaStrumento(strumentoSelezione);
        strumentoSelezioneAttivo = true;
        selezioneButton.Checked = true;
        spostaButton.Checked = false;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }

    private void AttivaStrumentoSposta()
    {
        if (canvas.EntitaSelezionata is null)
        {
            return;
        }

        canvas.UsaStrumento(new MoveTool(controller));
        strumentoSelezioneAttivo = false;
        selezioneButton.Checked = false;
        spostaButton.Checked = true;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }
}
