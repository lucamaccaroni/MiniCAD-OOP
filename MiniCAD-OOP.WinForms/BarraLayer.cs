using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms;

internal sealed class BarraLayer : ToolStrip
{
    private const string ColoreOggetto = "Dall'oggetto";

    private readonly DocumentoCAD documento;
    private readonly DrawingToolContext contesto;
    private readonly Func<EntitaGeometrica?> selezione;
    private readonly ToolStripComboBox layerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton visibileButton = new("Visibile") { CheckOnClick = true };
    private readonly ToolStripComboBox coloreCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton assegnaButton = new("Assegna selezione") { Enabled = false };
    private readonly ToolStripTextBox nomeText = new() { ToolTipText = "Nome del nuovo layer" };
    private bool aggiornamento;

    public BarraLayer(DocumentoCAD documento, DrawingToolContext contesto, Func<EntitaGeometrica?> selezione)
    {
        this.documento = documento;
        this.contesto = contesto;
        this.selezione = selezione;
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
        assegnaButton.Click += (_, _) => AssegnaSelezione();
        nuovoButton.Click += (_, _) => CreaLayer();
        nomeText.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CreaLayer();
            }
        };

        Aggiorna();
    }

    public event Action? LayerModificato;

    public event Action<string>? StatusChanged;

    public bool StaScrivendo => nomeText.Focused;

    public void ImpostaSelezioneDisponibile(bool disponibile)
    {
        assegnaButton.Enabled = disponibile;
    }

    // Riallinea i controlli al layer corrente senza rilanciare i loro eventi
    private void Aggiorna()
    {
        aggiornamento = true;
        layerCombo.Items.Clear();
        foreach (var layer in documento.Layers)
        {
            layerCombo.Items.Add(layer.Nome);
        }

        layerCombo.SelectedItem = contesto.Layer.Nome;
        visibileButton.Checked = contesto.Layer.Visibile;
        coloreCombo.SelectedItem = contesto.Layer.Colore is { } colore ? colore : ColoreOggetto;
        aggiornamento = false;
    }

    private void CambiaLayerCorrente()
    {
        if (aggiornamento || layerCombo.SelectedIndex < 0)
        {
            return;
        }

        contesto.ImpostaLayer(documento.Layers[layerCombo.SelectedIndex]);
        Aggiorna();
        LayerModificato?.Invoke();
    }

    private void CambiaVisibilita()
    {
        if (aggiornamento)
        {
            return;
        }

        if (visibileButton.Checked)
        {
            contesto.Layer.Attiva();
        }
        else
        {
            contesto.Layer.Disattiva();
        }

        LayerModificato?.Invoke();
    }

    private void CambiaColore()
    {
        if (aggiornamento)
        {
            return;
        }

        contesto.Layer.CambiaColore(coloreCombo.SelectedItem is Colore colore ? colore : null);
        LayerModificato?.Invoke();
    }

    private void AssegnaSelezione()
    {
        if (selezione() is not { } entita)
        {
            return;
        }

        entita.AssegnaLayer(contesto.Layer);
        StatusChanged?.Invoke($"{entita.Nome} assegnata al layer {contesto.Layer.Nome}.");
        LayerModificato?.Invoke();
    }

    private void CreaLayer()
    {
        if (string.IsNullOrWhiteSpace(nomeText.Text))
        {
            StatusChanged?.Invoke("Scrivi il nome del nuovo layer.");
            return;
        }

        try
        {
            contesto.ImpostaLayer(documento.CreaLayer(nomeText.Text));
        }
        catch (InvalidOperationException errore)
        {
            StatusChanged?.Invoke(errore.Message);
            return;
        }

        nomeText.Clear();
        Aggiorna();
        StatusChanged?.Invoke($"Creato il layer {contesto.Layer.Nome}.");
        LayerModificato?.Invoke();
    }
}
