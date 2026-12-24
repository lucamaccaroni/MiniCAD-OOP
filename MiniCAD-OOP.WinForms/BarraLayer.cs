using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.WinForms;

internal sealed class BarraLayer : ToolStrip
{
    private const string ColoreOggetto = "Dall'oggetto";

    private readonly EditorController controller;
    private readonly ToolStripComboBox layerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton visibileButton = new("Visibile") { CheckOnClick = true };
    private readonly ToolStripComboBox coloreCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton assegnaButton = new("Assegna selezione") { Enabled = false };
    private readonly ToolStripTextBox nomeText = new() { ToolTipText = "Nome del nuovo layer" };
    private bool aggiornamento;

    public BarraLayer(EditorController controller)
    {
        this.controller = controller;
        GripStyle = ToolStripGripStyle.Hidden;
        Dock = DockStyle.Top;

        coloreCombo.Items.Add(ColoreOggetto);
        foreach (var colore in Enum.GetValues<Colore>())
        {
            coloreCombo.Items.Add(colore);
        }

        var nuovoButton = new ToolStripButton("Nuovo layer");
        Items.AddRange(new ToolStripItem[]
        {
            new ToolStripLabel("Layer:"), layerCombo, visibileButton,
            new ToolStripLabel("Colore:"), coloreCombo, assegnaButton,
            new ToolStripSeparator(), nomeText, nuovoButton
        });

        layerCombo.SelectedIndexChanged += (_, _) => CambiaLayerCorrente();
        visibileButton.CheckedChanged += (_, _) => CambiaVisibilita();
        coloreCombo.SelectedIndexChanged += (_, _) => CambiaColore();
        assegnaButton.Click += (_, _) => controller.AssegnaSelezioneAlLayerCorrente();
        nuovoButton.Click += (_, _) => CreaLayer();
        nomeText.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CreaLayer();
            }
        };

        controller.LayerCambiati += Aggiorna;
        controller.DisponibilitaSelezioneCambiata += disponibile => assegnaButton.Enabled = disponibile;
        Aggiorna();
    }

    public bool StaScrivendo => nomeText.Focused;

    // Riallinea i controlli al layer corrente senza rilanciare i loro eventi
    private void Aggiorna()
    {
        aggiornamento = true;
        layerCombo.Items.Clear();
        foreach (var layer in controller.Documento.Layers)
        {
            layerCombo.Items.Add(layer.Nome);
        }

        var corrente = controller.LayerCorrente;
        layerCombo.SelectedItem = corrente.Nome;
        visibileButton.Checked = corrente.Visibile;
        coloreCombo.SelectedItem = corrente.Colore is { } colore ? colore : ColoreOggetto;
        aggiornamento = false;
    }

    private void CambiaLayerCorrente()
    {
        if (aggiornamento || layerCombo.SelectedIndex < 0)
        {
            return;
        }

        controller.ImpostaLayerCorrente(controller.Documento.Layers[layerCombo.SelectedIndex]);
    }

    private void CambiaVisibilita()
    {
        if (!aggiornamento)
        {
            controller.ImpostaVisibilita(controller.LayerCorrente, visibileButton.Checked);
        }
    }

    private void CambiaColore()
    {
        if (!aggiornamento)
        {
            controller.ImpostaColore(
                controller.LayerCorrente,
                coloreCombo.SelectedItem is Colore colore ? colore : null);
        }
    }

    private void CreaLayer()
    {
        if (controller.CreaLayer(nomeText.Text))
        {
            nomeText.Clear();
        }
    }
}
