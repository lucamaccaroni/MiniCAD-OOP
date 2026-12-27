using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms;

internal sealed class BarraLayer : ToolStrip
{
    private const string TestoDallOggetto = "Dall'oggetto";

    private static readonly (string Nome, int? Argb)[] OpzioniColore =
    {
        (TestoDallOggetto, null),
        ("Nero", unchecked((int)0xFF000000)),
        ("Rosso", unchecked((int)0xFFFF0000)),
        ("Verde", unchecked((int)0xFF008000)),
        ("Blu", unchecked((int)0xFF0000FF)),
        ("Giallo", unchecked((int)0xFFFFD700)),
        ("Magenta", unchecked((int)0xFFFF00FF)),
        ("Ciano", unchecked((int)0xFF00FFFF))
    };

    private readonly IEditorController controller;
    private readonly ToolStripComboBox layerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton visibileButton = new("Visibile") { CheckOnClick = true };
    private readonly ToolStripComboBox coloreCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ToolStripButton assegnaButton = new("Assegna selezione") { Enabled = false };
    private readonly ToolStripTextBox nomeText = new() { ToolTipText = "Nome del nuovo layer" };
    private EditorSnapshot snapshot;
    private bool aggiornamento;

    public BarraLayer(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;
        GripStyle = ToolStripGripStyle.Hidden;
        Dock = DockStyle.Top;

        foreach (var opzione in OpzioniColore)
        {
            coloreCombo.Items.Add(opzione.Nome);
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
        assegnaButton.Click += (_, _) => controller.AssegnaSelezionataAlLayerCorrente();
        nuovoButton.Click += (_, _) => CreaLayer();
        nomeText.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CreaLayer();
            }
        };

        snapshot = controller.GetSnapshot();
        controller.StatoCambiato += Aggiorna;
        Aggiorna(snapshot);
    }

    public bool StaScrivendo => nomeText.Focused;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            controller.StatoCambiato -= Aggiorna;
        }

        base.Dispose(disposing);
    }

    // Riallinea i controlli allo snapshot senza rilanciare i loro eventi
    private void Aggiorna(EditorSnapshot snapshot)
    {
        this.snapshot = snapshot;
        aggiornamento = true;
        try
        {
            layerCombo.Items.Clear();
            foreach (var layer in snapshot.Layers)
            {
                layerCombo.Items.Add(layer.Nome);
            }

            var corrente = TrovaLayer(snapshot, snapshot.NomeLayerCorrente);
            layerCombo.SelectedItem = corrente?.Nome;
            visibileButton.Checked = corrente?.Visibile ?? false;
            coloreCombo.SelectedIndex = -1;
            if (corrente is not null)
            {
                var testoColore = TrovaTestoColore(corrente.ColoreArgb);
                if (testoColore is not null)
                {
                    coloreCombo.SelectedItem = testoColore;
                }
            }

            assegnaButton.Enabled = snapshot.IdEntitaSelezionata != null;
        }
        finally
        {
            aggiornamento = false;
        }
    }

    private void CambiaLayerCorrente()
    {
        if (aggiornamento || layerCombo.SelectedItem is not string nomeLayer)
        {
            return;
        }

        if (!controller.ImpostaLayerCorrentePerNome(nomeLayer))
        {
            Aggiorna(snapshot);
        }
    }

    private void CambiaVisibilita()
    {
        if (aggiornamento)
        {
            return;
        }

        var corrente = TrovaLayer(snapshot, snapshot.NomeLayerCorrente);
        if (corrente is null)
        {
            Aggiorna(snapshot);
            return;
        }

        if (!controller.ImpostaVisibilitaLayer(corrente.Nome, visibileButton.Checked))
        {
            Aggiorna(snapshot);
        }
    }

    private void CambiaColore()
    {
        if (aggiornamento)
        {
            return;
        }

        var corrente = TrovaLayer(snapshot, snapshot.NomeLayerCorrente);
        if (corrente is null
            || !ProvaTrovaColore(coloreCombo.SelectedItem, out var coloreArgb))
        {
            Aggiorna(snapshot);
            return;
        }

        if (!controller.ImpostaColoreLayer(corrente.Nome, coloreArgb))
        {
            Aggiorna(snapshot);
        }
    }

    private void CreaLayer()
    {
        if (controller.CreaLayer(nomeText.Text))
        {
            nomeText.Clear();
        }
    }

    private static LayerViewData? TrovaLayer(EditorSnapshot snapshot, string? nome)
    {
        if (nome is null)
        {
            return null;
        }

        foreach (var layer in snapshot.Layers)
        {
            if (string.Equals(layer.Nome, nome, StringComparison.OrdinalIgnoreCase))
            {
                return layer;
            }
        }

        return null;
    }

    private static bool ProvaTrovaColore(object? elemento, out int? coloreArgb)
    {
        foreach (var opzione in OpzioniColore)
        {
            if (string.Equals(opzione.Nome, elemento as string, StringComparison.Ordinal))
            {
                coloreArgb = opzione.Argb;
                return true;
            }
        }

        coloreArgb = null;
        return false;
    }

    private static string? TrovaTestoColore(int? coloreArgb)
    {
        foreach (var opzione in OpzioniColore)
        {
            if (opzione.Argb == coloreArgb)
            {
                return opzione.Nome;
            }
        }

        return null;
    }
}
