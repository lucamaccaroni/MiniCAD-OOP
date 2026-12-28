using System.Drawing;
using System.Drawing.Drawing2D;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class MoveTool :
    IDrawingTool,
    IMouseUpDrawingTool,
    IMouseCaptureDrawingTool,
    IPreviewDrawingTool
{
    private readonly IEditorController controller;
    private EntitaViewData? entitaDaSpostare;
    private int? idEntitaDaSpostare;
    private CoordinateMondo inizioTrascinamento;
    private bool trascinamentoAttivo;
    private bool errorePreviewSegnalato;

    public MoveTool(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;
    }

    public event Action<string>? StatusChanged;

    public event Action? PreviewChanged;

    public event Action<bool>? MouseCaptureRequested;

    public EntitaViewData? EntitaDaSpostare => entitaDaSpostare;

    public EntitaViewData? EntitaAnteprima { get; private set; }

    public void OnMouseDown(PosizionePuntatore posizione)
    {
        if (trascinamentoAttivo)
        {
            return;
        }

        var snapshot = controller.GetSnapshot();
        var idSelezionato = snapshot.IdEntitaSelezionata;
        var entita = idSelezionato is { } id
            ? snapshot.EntitaVisibili.FirstOrDefault(candidata => candidata.Id == id)
            : null;
        if (entita is null)
        {
            StatusChanged?.Invoke("Seleziona un'entità prima di spostarla.");
            return;
        }

        if (!CoordinateValide(posizione.Mondo))
        {
            StatusChanged?.Invoke("Coordinate non valide: lo spostamento non è iniziato.");
            return;
        }

        AggiornaAnteprima(null);
        idEntitaDaSpostare = entita.Id;
        entitaDaSpostare = entita;
        inizioTrascinamento = posizione.Mondo;
        trascinamentoAttivo = true;
        errorePreviewSegnalato = false;

        var avviato = false;
        try
        {
            MouseCaptureRequested?.Invoke(true);
            StatusChanged?.Invoke(
                $"Sposta {entita.Nome}: trascina e rilascia, oppure premi Esc.");
            controller.StatoCambiato += GestisciStatoCambiato;
            avviato = true;
        }
        finally
        {
            if (!avviato)
            {
                try
                {
                    TerminaTrascinamento();
                }
                finally
                {
                    MouseCaptureRequested?.Invoke(false);
                }
            }
        }
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
        if (!trascinamentoAttivo)
        {
            return;
        }

        var completato = false;
        try
        {
            if (!SelezioneAncoraAttiva())
            {
                completato = true;
                Cancel();
                return;
            }

            AggiornaAnteprimaDaPosizione(posizione);
            completato = true;
        }
        finally
        {
            if (!completato)
            {
                try
                {
                    TerminaTrascinamento();
                }
                finally
                {
                    MouseCaptureRequested?.Invoke(false);
                }
            }
        }
    }

    public void OnMouseUp(PosizionePuntatore posizione)
    {
        if (!trascinamentoAttivo)
        {
            return;
        }

        var idIniziale = idEntitaDaSpostare;
        var inizio = inizioTrascinamento;
        try
        {
            TerminaTrascinamento();

            if (idIniziale is not { } id
                || controller.GetSnapshot().IdEntitaSelezionata != id)
            {
                StatusChanged?.Invoke("Spostamento annullato.");
                return;
            }

            var deltaX = posizione.Mondo.X - inizio.X;
            var deltaY = posizione.Mondo.Y - inizio.Y;
            if (!CoordinateValide(posizione.Mondo)
                || !double.IsFinite(deltaX)
                || !double.IsFinite(deltaY))
            {
                StatusChanged?.Invoke("Spostamento annullato: coordinate non valide.");
                return;
            }

            if (deltaX == 0 && deltaY == 0)
            {
                StatusChanged?.Invoke("Nessuno spostamento applicato.");
                return;
            }

            _ = controller.SpostaSelezionata(deltaX, deltaY);
        }
        finally
        {
            MouseCaptureRequested?.Invoke(false);
        }
    }

    public void Cancel()
    {
        if (!trascinamentoAttivo)
        {
            return;
        }

        try
        {
            TerminaTrascinamento();
            StatusChanged?.Invoke("Spostamento annullato.");
        }
        finally
        {
            MouseCaptureRequested?.Invoke(false);
        }
    }

    public void DrawPreview(
        Graphics graphics,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
        var anteprima = EntitaAnteprima;
        if (anteprima is null || anteprima.Vertici.Count == 0)
        {
            return;
        }

        var colore = Color.FromArgb(anteprima.ColoreArgb);
        using var penna = new Pen(colore, 2)
        {
            DashStyle = DashStyle.Dash
        };

        if (anteprima.Tipo == TipoEntita.Punto)
        {
            var centro = Proietta(anteprima.Vertici[0], worldToScreen);
            using var pennello = new SolidBrush(colore);
            graphics.FillEllipse(pennello, centro.X - 4, centro.Y - 4, 8, 8);
            return;
        }

        if (anteprima.Tipo == TipoEntita.Linea)
        {
            if (anteprima.Vertici.Count < 2)
            {
                return;
            }

            graphics.DrawLine(
                penna,
                Proietta(anteprima.Vertici[0], worldToScreen),
                Proietta(anteprima.Vertici[1], worldToScreen));
            return;
        }

        if (anteprima.Tipo is TipoEntita.Triangolo or TipoEntita.Rettangolo or TipoEntita.Quadrato)
        {
            var vertici = anteprima.Vertici
                .Select(vertice => Proietta(vertice, worldToScreen))
                .ToArray();
            if (vertici.Length >= 3)
            {
                graphics.DrawPolygon(penna, vertici);
            }
        }
    }

    private void AggiornaAnteprimaDaPosizione(PosizionePuntatore posizione)
    {
        if (entitaDaSpostare is null)
        {
            AggiornaAnteprima(null);
            return;
        }

        if (!CoordinateValide(posizione.Mondo))
        {
            AggiornaAnteprima(null);
            SegnalaErrorePreview("Coordinate non valide: la preview è stata rimossa.");
            return;
        }

        var deltaX = posizione.Mondo.X - inizioTrascinamento.X;
        var deltaY = posizione.Mondo.Y - inizioTrascinamento.Y;
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
        {
            AggiornaAnteprima(null);
            SegnalaErrorePreview("Spostamento non valido: la preview è stata rimossa.");
            return;
        }

        if (deltaX == 0 && deltaY == 0)
        {
            errorePreviewSegnalato = false;
            AggiornaAnteprima(null);
            return;
        }

        if (!ProvaCreaAnteprima(
            entitaDaSpostare,
            deltaX,
            deltaY,
            out var anteprima))
        {
            AggiornaAnteprima(null);
            SegnalaErrorePreview("Spostamento non valido: la preview è stata rimossa.");
            return;
        }

        errorePreviewSegnalato = false;
        AggiornaAnteprima(anteprima);
    }

    private bool SelezioneAncoraAttiva()
    {
        return idEntitaDaSpostare is { } id
            && controller.GetSnapshot().IdEntitaSelezionata == id;
    }

    private void GestisciStatoCambiato(EditorSnapshot snapshot)
    {
        if (!trascinamentoAttivo)
        {
            return;
        }

        if (idEntitaDaSpostare is { } id
            && snapshot.IdEntitaSelezionata == id)
        {
            return;
        }

        Cancel();
    }

    private static bool ProvaCreaAnteprima(
        EntitaViewData entita,
        double deltaX,
        double deltaY,
        out EntitaViewData? anteprima)
    {
        var vertici = new Coordinate2D[entita.Vertici.Count];
        for (var indice = 0; indice < vertici.Length; indice++)
        {
            var vertice = entita.Vertici[indice];
            var nuovoX = vertice.X + deltaX;
            var nuovoY = vertice.Y + deltaY;
            if (!double.IsFinite(nuovoX) || !double.IsFinite(nuovoY))
            {
                anteprima = null;
                return false;
            }

            vertici[indice] = new Coordinate2D(nuovoX, nuovoY);
        }

        anteprima = new EntitaViewData(
            entita.Id,
            entita.Nome,
            entita.Tipo,
            entita.ColoreArgb,
            entita.NomeLayer,
            vertici);
        return true;
    }

    private void TerminaTrascinamento()
    {
        trascinamentoAttivo = false;
        controller.StatoCambiato -= GestisciStatoCambiato;
        errorePreviewSegnalato = false;
        inizioTrascinamento = default;
        idEntitaDaSpostare = null;
        entitaDaSpostare = null;
        AggiornaAnteprima(null);
    }

    private void AggiornaAnteprima(EntitaViewData? anteprima)
    {
        if (AnteprimaUguale(EntitaAnteprima, anteprima))
        {
            return;
        }

        EntitaAnteprima = anteprima;
        PreviewChanged?.Invoke();
    }

    private static bool AnteprimaUguale(
        EntitaViewData? prima,
        EntitaViewData? seconda)
    {
        if (ReferenceEquals(prima, seconda))
        {
            return true;
        }

        if (prima is null || seconda is null)
        {
            return false;
        }

        if (prima.Id != seconda.Id
            || prima.Nome != seconda.Nome
            || prima.Tipo != seconda.Tipo
            || prima.ColoreArgb != seconda.ColoreArgb
            || prima.NomeLayer != seconda.NomeLayer
            || prima.Vertici.Count != seconda.Vertici.Count)
        {
            return false;
        }

        for (var indice = 0; indice < prima.Vertici.Count; indice++)
        {
            if (prima.Vertici[indice] != seconda.Vertici[indice])
            {
                return false;
            }
        }

        return true;
    }

    private void SegnalaErrorePreview(string messaggio)
    {
        if (errorePreviewSegnalato)
        {
            return;
        }

        errorePreviewSegnalato = true;
        StatusChanged?.Invoke(messaggio);
    }

    private static PointF Proietta(
        Coordinate2D vertice,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
        return worldToScreen(new CoordinateMondo(vertice.X, vertice.Y));
    }

    private static bool CoordinateValide(CoordinateMondo coordinate)
    {
        return double.IsFinite(coordinate.X) && double.IsFinite(coordinate.Y);
    }
}
