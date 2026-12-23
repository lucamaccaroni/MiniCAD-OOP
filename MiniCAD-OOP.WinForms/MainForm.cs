using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms;

internal sealed class MainForm : Form
{
    private readonly DocumentoCAD documento;
    private readonly CanvasControl canvas;
    private readonly ToolStripButton puntoButton;
    private readonly ToolStripButton lineaButton;
    private readonly ToolStripButton rettangoloButton;
    private readonly ToolStripButton quadratoButton;
    private readonly ToolStripButton triangoloButton;
    private readonly ToolStripButton selezioneButton;
    private readonly ToolStripButton spostaButton;
    private readonly ToolStripButton eliminaButton;
    private readonly ToolStripStatusLabel statoLabel;
    private readonly PointTool strumentoPunto;
    private readonly LineTool strumentoLinea;
    private readonly RectangleTool strumentoRettangolo;
    private readonly SquareTool strumentoQuadrato;
    private readonly TriangleTool strumentoTriangolo;
    private readonly SelectionTool strumentoSelezione;

    public MainForm()
    {
        Text = "MiniCAD-OOP";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 700);

        documento = CreaDocumentoDimostrativo();

        var contesto = new DrawingToolContext(CreaGeneratoreId(), documento.Entita[0].Layer);
        strumentoPunto = new PointTool(contesto);
        strumentoLinea = new LineTool(contesto);
        strumentoRettangolo = new RectangleTool(contesto);
        strumentoQuadrato = new SquareTool(contesto);
        strumentoTriangolo = new TriangleTool(contesto);

        statoLabel = new ToolStripStatusLabel("Pronto.");
        canvas = new CanvasControl(documento);
        canvas.StatusChanged += messaggio => statoLabel.Text = messaggio;
        strumentoSelezione = new SelectionTool(
            documento,
            coordinate => canvas.WorldToScreen(coordinate.X, coordinate.Y));

        selezioneButton = new ToolStripButton("Selezione") { CheckOnClick = false };
        spostaButton = new ToolStripButton("Sposta") { Enabled = false };
        eliminaButton = new ToolStripButton("Elimina") { Enabled = false };
        canvas.SelectionAvailabilityChanged += disponibile =>
        {
            eliminaButton.Enabled = disponibile;
            spostaButton.Enabled = disponibile;
        };
        puntoButton = new ToolStripButton("Punto") { CheckOnClick = false };
        lineaButton = new ToolStripButton("Linea") { CheckOnClick = false };
        rettangoloButton = new ToolStripButton("Rettangolo") { CheckOnClick = false };
        quadratoButton = new ToolStripButton("Quadrato") { CheckOnClick = false };
        triangoloButton = new ToolStripButton("Triangolo") { CheckOnClick = false };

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

        var pulsantiCreazione = barraStrumenti.Items
            .OfType<ToolStripButton>()
            .Where(b => b != selezioneButton && b != spostaButton && b != eliminaButton)
            .ToArray();

        barraStrumenti.Items.Add(new ToolStripSeparator());
        foreach (var layer in documento.Entita.Select(entita => entita.Layer).Distinct().ToArray())
        {
            var layerButton = new ToolStripButton($"Layer {layer.Nome}")
            {
                CheckOnClick = true,
                Checked = true
            };
            layerButton.CheckedChanged += (_, _) =>
            {
                if (layerButton.Checked)
                {
                    layer.Attiva();
                }
                else
                {
                    layer.Disattiva();
                }

                // Sul layer di disegno nascosto non si possono creare entità
                if (ReferenceEquals(layer, contesto.Layer))
                {
                    foreach (var pulsante in pulsantiCreazione)
                    {
                        pulsante.Enabled = layer.Visibile;
                    }
                }

                if (!layer.Visibile)
                {
                    AttivaStrumentoSelezione();
                }

                canvas.AggiornaVisibilita();
            };
            barraStrumenti.Items.Add(layerButton);
        }

        var barraStato = new StatusStrip { Dock = DockStyle.Bottom };
        barraStato.Items.Add(statoLabel);

        Controls.Add(canvas);
        Controls.Add(barraStato);
        Controls.Add(barraStrumenti);

        AttivaStrumentoPunto();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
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

    private void EliminaEntitaSelezionata()
    {
        canvas.EliminaEntitaSelezionata();
    }

    private static DocumentoCAD CreaDocumentoDimostrativo()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Disegno dimostrativo");

        var puntoInizio = new Punto(1, "Inizio", Colore.Blu, layer, -6, 0);
        var puntoFine = new Punto(2, "Fine", Colore.Blu, layer, -3, 4);
        var puntoRiferimento = new Punto(3, "Riferimento", Colore.Verde, layer, -4, 1);
        var linea = new Linea(4, "Segmento", Colore.Rosso, layer, puntoInizio, puntoFine);
        var layerFigure = new Layer("Figure");
        var triangolo = new Triangolo(
            5,
            "Triangolo",
            Colore.Giallo,
            layerFigure,
            new[]
            {
                new Punto(101, "Vertice T1", Colore.Giallo, layerFigure, 0, 0),
                new Punto(102, "Vertice T2", Colore.Giallo, layerFigure, 4, 0),
                new Punto(103, "Vertice T3", Colore.Giallo, layerFigure, 0, 3)
            });
        var rettangolo = new Rettangolo(
            6,
            "Rettangolo",
            Colore.Ciano,
            layerFigure,
            new[]
            {
                new Punto(201, "Vertice R1", Colore.Ciano, layerFigure, 7, 0),
                new Punto(202, "Vertice R2", Colore.Ciano, layerFigure, 13, 0),
                new Punto(203, "Vertice R3", Colore.Ciano, layerFigure, 13, 3),
                new Punto(204, "Vertice R4", Colore.Ciano, layerFigure, 7, 3)
            });
        var quadrato = new Quadrato(
            7,
            "Quadrato",
            Colore.Magenta,
            layerFigure,
            new[]
            {
                new Punto(301, "Vertice Q1", Colore.Magenta, layerFigure, 16, 0),
                new Punto(302, "Vertice Q2", Colore.Magenta, layerFigure, 18, 0),
                new Punto(303, "Vertice Q3", Colore.Magenta, layerFigure, 18, 2),
                new Punto(304, "Vertice Q4", Colore.Magenta, layerFigure, 16, 2)
            });

        documento.AggiungiEntita(puntoInizio);
        documento.AggiungiEntita(puntoFine);
        documento.AggiungiEntita(puntoRiferimento);
        documento.AggiungiEntita(linea);
        documento.AggiungiEntita(triangolo);
        documento.AggiungiEntita(rettangolo);
        documento.AggiungiEntita(quadrato);

        return documento;
    }

    private Func<int> CreaGeneratoreId()
    {
        var idUsati = new HashSet<int>();

        foreach (var entita in documento.Entita)
        {
            idUsati.Add(entita.Id);

            switch (entita)
            {
                case Punto punto:
                    idUsati.Add(punto.Id);
                    break;
                case Linea linea:
                    idUsati.Add(linea.Inizio.Id);
                    idUsati.Add(linea.Fine.Id);
                    break;
                case FiguraGeometrica figura:
                    foreach (var vertice in figura.Vertici)
                    {
                        idUsati.Add(vertice.Id);
                    }

                    break;
            }
        }

        var prossimoId = 0;
        return () =>
        {
            while (idUsati.Contains(prossimoId))
            {
                if (prossimoId == int.MaxValue)
                {
                    throw new InvalidOperationException("Non sono disponibili altri ID.");
                }

                prossimoId++;
            }

            var id = prossimoId;
            idUsati.Add(id);
            if (prossimoId < int.MaxValue)
            {
                prossimoId++;
            }

            return id;
        };
    }

    private void AttivaStrumentoPunto()
    {
        canvas.UsaStrumento(strumentoPunto);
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
        canvas.UsaStrumento(strumentoSelezione);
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
        if (canvas.EntitaSelezionata is not { } entita)
        {
            return;
        }

        canvas.UsaStrumento(new MoveTool(entita));
        selezioneButton.Checked = false;
        spostaButton.Checked = true;
        puntoButton.Checked = false;
        lineaButton.Checked = false;
        rettangoloButton.Checked = false;
        quadratoButton.Checked = false;
        triangoloButton.Checked = false;
    }
}
