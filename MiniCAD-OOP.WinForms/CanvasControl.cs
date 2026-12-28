using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms.Tools;
using DrawingColor = System.Drawing.Color;
using DrawingPointF = System.Drawing.PointF;

namespace MiniCAD_OOP.WinForms;

public sealed class CanvasControl : Control
{
    private const float MargineVista = 40;
    private const int SpaziaturaGriglia = 1;
    private const float RaggioPunto = 4;
    private const float RaggioEvidenziazionePunto = 7;

    private readonly IEditorController controller;
    private EditorSnapshot snapshot;
    private IDrawingTool? strumentoAttivo;
    private bool catturaMouseAttiva;

    public CanvasControl(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;
        snapshot = NormalizzaSnapshot(controller.GetSnapshot());
        controller.StatoCambiato += AggiornaSnapshot;
        controller.Messaggio += SegnalaStato;

        BackColor = DrawingColor.White;
        DoubleBuffered = true;
        ResizeRedraw = true;
        TabStop = true;
        Dock = DockStyle.Fill;
    }

    public event Action<string>? StatusChanged;

    public bool HaSelezione => EntitaSelezionata is not null;

    public EntitaViewData? EntitaSelezionata
    {
        get
        {
            if (snapshot.IdEntitaSelezionata is not { } idSelezionato)
            {
                return null;
            }

            return snapshot.EntitaVisibili
                .FirstOrDefault(entita => entita.Id == idSelezionato);
        }
    }

    public bool EliminaEntitaSelezionata()
    {
        // Lo strumento va fermato prima di eliminare l'entità che sta spostando
        if (snapshot.IdEntitaSelezionata is { } idSelezionato
            && strumentoAttivo is IPreviewDrawingTool { EntitaAnteprima: { } anteprima }
            && anteprima.Id == idSelezionato)
        {
            strumentoAttivo.Cancel();
        }

        return controller.EliminaSelezionata();
    }

    public DrawingPointF WorldToScreen(double x, double y)
    {
        var scala = CalcolaScala();
        var centroX = ClientSize.Width / 2f;
        var centroY = ClientSize.Height / 2f;

        return new DrawingPointF(
            centroX + (float)(x * scala),
            centroY - (float)(y * scala));
    }

    public CoordinateMondo ScreenToWorld(Point posizione)
    {
        var scala = CalcolaScala();
        var centroX = ClientSize.Width / 2d;
        var centroY = ClientSize.Height / 2d;

        return new CoordinateMondo(
            (posizione.X - centroX) / scala,
            (centroY - posizione.Y) / scala);
    }

    public void UsaStrumento(IDrawingTool strumento)
    {
        ArgumentNullException.ThrowIfNull(strumento);
        if (ReferenceEquals(strumentoAttivo, strumento))
        {
            return;
        }

        if (strumentoAttivo is not null)
        {
            ScollegaEventiStrumento(strumentoAttivo);
            strumentoAttivo.Cancel();
        }

        RilasciaCatturaMouse();
        strumentoAttivo = strumento;
        CollegaEventiStrumento(strumentoAttivo);
        SegnalaStato("Strumento attivo.");
        Invalidate();
    }

    public void AnnullaOperazione()
    {
        strumentoAttivo?.Cancel();
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                var strumento = strumentoAttivo;
                try
                {
                    if (strumento is not null)
                    {
                        try
                        {
                            strumento.Cancel();
                        }
                        finally
                        {
                            ScollegaEventiStrumento(strumento);
                            strumentoAttivo = null;
                        }
                    }
                }
                finally
                {
                    RilasciaCatturaMouse();
                    controller.StatoCambiato -= AggiornaSnapshot;
                    controller.Messaggio -= SegnalaStato;
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button == MouseButtons.Left)
        {
            strumentoAttivo?.OnMouseDown(CreaPosizionePuntatore(e.Location));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        strumentoAttivo?.OnMouseMove(CreaPosizionePuntatore(e.Location));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button == MouseButtons.Left
            && strumentoAttivo is IMouseUpDrawingTool strumentoCompletamento)
        {
            strumentoCompletamento.OnMouseUp(CreaPosizionePuntatore(e.Location));
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);

        if (!Capture && catturaMouseAttiva)
        {
            catturaMouseAttiva = false;
            strumentoAttivo?.Cancel();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(DrawingColor.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        DisegnaGriglia(e.Graphics);
        DisegnaAssi(e.Graphics);

        var stato = snapshot;
        var anteprima = (strumentoAttivo as IPreviewDrawingTool)?.EntitaAnteprima;
        foreach (var entita in stato.EntitaVisibili)
        {
            if (anteprima is not null && anteprima.Id == entita.Id)
            {
                continue;
            }

            DisegnaEntita(e.Graphics, entita);
        }

        if (anteprima is not null
            && stato.IdEntitaSelezionata == anteprima.Id)
        {
            DisegnaEvidenziazione(e.Graphics, anteprima);
        }
        else if (stato.IdEntitaSelezionata is { } idSelezionato)
        {
            var selezionata = stato.EntitaVisibili
                .FirstOrDefault(entita => entita.Id == idSelezionato);
            if (selezionata is not null)
            {
                DisegnaEvidenziazione(e.Graphics, selezionata);
            }
        }

        strumentoAttivo?.DrawPreview(
            e.Graphics,
            coordinate => WorldToScreen(coordinate.X, coordinate.Y));
    }

    private PosizionePuntatore CreaPosizionePuntatore(Point posizioneSchermo)
    {
        return new PosizionePuntatore(posizioneSchermo, ScreenToWorld(posizioneSchermo));
    }

    private void AggiornaSnapshot(EditorSnapshot nuovoSnapshot)
    {
        snapshot = NormalizzaSnapshot(nuovoSnapshot);
        Invalidate();
    }

    private static EditorSnapshot NormalizzaSnapshot(EditorSnapshot? snapshot)
    {
        return snapshot ?? new EditorSnapshot(
            Array.Empty<EntitaViewData>(),
            Array.Empty<LayerViewData>(),
            null,
            null);
    }

    private void CollegaEventiStrumento(IDrawingTool strumento)
    {
        strumento.StatusChanged += SegnalaStato;

        if (strumento is IPreviewDrawingTool strumentoAnteprima)
        {
            strumentoAnteprima.PreviewChanged += Invalidate;
        }

        if (strumento is IMouseCaptureDrawingTool strumentoCattura)
        {
            strumentoCattura.MouseCaptureRequested += ImpostaCatturaMouse;
        }
    }

    private void ScollegaEventiStrumento(IDrawingTool strumento)
    {
        strumento.StatusChanged -= SegnalaStato;

        if (strumento is IPreviewDrawingTool strumentoAnteprima)
        {
            strumentoAnteprima.PreviewChanged -= Invalidate;
        }

        if (strumento is IMouseCaptureDrawingTool strumentoCattura)
        {
            strumentoCattura.MouseCaptureRequested -= ImpostaCatturaMouse;
        }
    }

    private void ImpostaCatturaMouse(bool attiva)
    {
        catturaMouseAttiva = attiva;
        Capture = attiva;
    }

    private void RilasciaCatturaMouse()
    {
        catturaMouseAttiva = false;
        Capture = false;
    }

    private float CalcolaScala()
    {
        var larghezzaDisponibile = Math.Max(1, ClientSize.Width - 2 * MargineVista);
        var altezzaDisponibile = Math.Max(1, ClientSize.Height - 2 * MargineVista);
        return Math.Max(1, Math.Min(larghezzaDisponibile, altezzaDisponibile) / 24f);
    }

    private void DisegnaGriglia(Graphics graphics)
    {
        using var penna = new Pen(DrawingColor.FromArgb(238, 238, 238));
        var scala = CalcolaScala();
        var mezzoLarghezza = ClientSize.Width / (2 * scala);
        var mezzoAltezza = ClientSize.Height / (2 * scala);
        var minimoX = (int)Math.Floor(-mezzoLarghezza);
        var massimoX = (int)Math.Ceiling(mezzoLarghezza);
        var minimoY = (int)Math.Floor(-mezzoAltezza);
        var massimoY = (int)Math.Ceiling(mezzoAltezza);

        for (var x = minimoX; x <= massimoX; x += SpaziaturaGriglia)
        {
            var inizio = WorldToScreen(x, minimoY * SpaziaturaGriglia);
            var fine = WorldToScreen(x, massimoY * SpaziaturaGriglia);
            graphics.DrawLine(penna, inizio, fine);
        }

        for (var y = minimoY; y <= massimoY; y += SpaziaturaGriglia)
        {
            var inizio = WorldToScreen(minimoX * SpaziaturaGriglia, y);
            var fine = WorldToScreen(massimoX * SpaziaturaGriglia, y);
            graphics.DrawLine(penna, inizio, fine);
        }
    }

    private void DisegnaAssi(Graphics graphics)
    {
        using var penna = new Pen(DrawingColor.FromArgb(150, 150, 150), 1.5f);
        var origine = WorldToScreen(0, 0);

        graphics.DrawLine(penna, 0, origine.Y, ClientSize.Width, origine.Y);
        graphics.DrawLine(penna, origine.X, 0, origine.X, ClientSize.Height);
    }

    private void DisegnaEntita(Graphics graphics, EntitaViewData? entita)
    {
        if (entita is null)
        {
            return;
        }

        var colore = DrawingColor.FromArgb(entita.ColoreArgb);
        try
        {
            if (entita.Tipo == TipoEntita.Punto)
            {
                if (entita.Vertici.Count < 1
                    || !ProvaProietta(entita.Vertici[0], out var centro))
                {
                    return;
                }

                using var pennello = new SolidBrush(colore);
                DisegnaPunto(graphics, centro, pennello);
                return;
            }

            if (entita.Tipo == TipoEntita.Linea)
            {
                if (entita.Vertici.Count < 2
                    || !ProvaProietta(entita.Vertici[0], out var inizio)
                    || !ProvaProietta(entita.Vertici[1], out var fine))
                {
                    return;
                }

                using var penna = new Pen(colore, 2);
                graphics.DrawLine(penna, inizio, fine);
                return;
            }

            if (entita.Tipo is TipoEntita.Triangolo or TipoEntita.Rettangolo or TipoEntita.Quadrato)
            {
                if (!ProvaProiettaPoligono(entita, out var vertici))
                {
                    return;
                }

                using var penna = new Pen(colore, 2);
                graphics.DrawPolygon(penna, vertici);
            }
        }
        catch (ArgumentException)
        {
        }
        catch (OverflowException)
        {
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
        }
    }

    private static void DisegnaPunto(Graphics graphics, DrawingPointF centro, Brush pennello)
    {
        graphics.FillEllipse(
            pennello,
            centro.X - RaggioPunto,
            centro.Y - RaggioPunto,
            RaggioPunto * 2,
            RaggioPunto * 2);
    }

    private void DisegnaEvidenziazione(Graphics graphics, EntitaViewData? entita)
    {
        if (entita is null)
        {
            return;
        }

        try
        {
            using var penna = new Pen(DrawingColor.DodgerBlue, 3);

            if (entita.Tipo == TipoEntita.Punto)
            {
                if (entita.Vertici.Count < 1
                    || !ProvaProietta(entita.Vertici[0], out var centro))
                {
                    return;
                }

                graphics.DrawEllipse(
                    penna,
                    centro.X - RaggioEvidenziazionePunto,
                    centro.Y - RaggioEvidenziazionePunto,
                    RaggioEvidenziazionePunto * 2,
                    RaggioEvidenziazionePunto * 2);
                return;
            }

            if (entita.Tipo == TipoEntita.Linea)
            {
                if (entita.Vertici.Count < 2
                    || !ProvaProietta(entita.Vertici[0], out var inizio)
                    || !ProvaProietta(entita.Vertici[1], out var fine))
                {
                    return;
                }

                graphics.DrawLine(penna, inizio, fine);
                return;
            }

            if (entita.Tipo is TipoEntita.Triangolo or TipoEntita.Rettangolo or TipoEntita.Quadrato)
            {
                if (!ProvaProiettaPoligono(entita, out var vertici))
                {
                    return;
                }

                graphics.DrawPolygon(penna, vertici);
            }
        }
        catch (ArgumentException)
        {
        }
        catch (OverflowException)
        {
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
        }
    }

    private bool ProvaProiettaPoligono(
        EntitaViewData entita,
        out DrawingPointF[] vertici)
    {
        vertici = Array.Empty<DrawingPointF>();
        if (entita.Vertici.Count < 3)
        {
            return false;
        }

        var risultato = new DrawingPointF[entita.Vertici.Count];
        for (var indice = 0; indice < risultato.Length; indice++)
        {
            if (!ProvaProietta(entita.Vertici[indice], out risultato[indice]))
            {
                return false;
            }
        }

        vertici = risultato;
        return true;
    }

    private bool ProvaProietta(Coordinate2D vertice, out DrawingPointF punto)
    {
        punto = default;
        if (!double.IsFinite(vertice.X) || !double.IsFinite(vertice.Y))
        {
            return false;
        }

        punto = ToPointF(vertice.X, vertice.Y);
        return float.IsFinite(punto.X) && float.IsFinite(punto.Y);
    }

    private void SegnalaStato(string messaggio)
    {
        StatusChanged?.Invoke(messaggio);
    }

    private DrawingPointF ToPointF(double x, double y)
    {
        return WorldToScreen(x, y);
    }
}
