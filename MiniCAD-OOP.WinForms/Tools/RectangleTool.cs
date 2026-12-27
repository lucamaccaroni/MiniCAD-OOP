using System.Drawing.Drawing2D;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class RectangleTool : IDrawingTool, IPreviewDrawingTool
{
    private const double DistanzaMinimaMondo = 0.1;

    private readonly IEditorController controller;
    private CoordinateMondo? inizio;
    private CoordinateMondo anteprima;
    private bool erroreDimensioniSegnalato;

    public RectangleTool(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;
    }

    public event Action? PreviewChanged;

    public event Action<string>? StatusChanged;

    public void OnMouseDown(PosizionePuntatore posizione)
    {
        var coordinateMondo = posizione.Mondo;
        if (!CoordinateValide(coordinateMondo))
        {
            StatusChanged?.Invoke("Coordinate non valide: X e Y devono essere valori finiti.");
            return;
        }

        if (inizio is null)
        {
            inizio = coordinateMondo;
            anteprima = coordinateMondo;
            erroreDimensioniSegnalato = false;
            PreviewChanged?.Invoke();
            StatusChanged?.Invoke("Rettangolo: seleziona l'angolo opposto. Premi Esc per annullare.");
            return;
        }

        if (!DimensioniValide(inizio.Value, coordinateMondo))
        {
            SegnalaDimensioniNonValide();
            return;
        }

        var anteprimaCambiata = anteprima.X != coordinateMondo.X
            || anteprima.Y != coordinateMondo.Y;
        anteprima = coordinateMondo;
        erroreDimensioniSegnalato = false;

        var minimoX = Math.Min(inizio.Value.X, coordinateMondo.X);
        var massimoX = Math.Max(inizio.Value.X, coordinateMondo.X);
        var minimoY = Math.Min(inizio.Value.Y, coordinateMondo.Y);
        var massimoY = Math.Max(inizio.Value.Y, coordinateMondo.Y);
        var vertici = new[]
        {
            new Coordinate2D(minimoX, minimoY),
            new Coordinate2D(massimoX, minimoY),
            new Coordinate2D(massimoX, massimoY),
            new Coordinate2D(minimoX, massimoY)
        };

        var creato = false;
        try
        {
            creato = controller.CreaRettangolo(vertici);
            if (creato)
            {
                inizio = null;
                anteprima = default;
                erroreDimensioniSegnalato = false;
                PreviewChanged?.Invoke();
                StatusChanged?.Invoke("Rettangolo creato.");
                return;
            }
        }
        finally
        {
            if (!creato && anteprimaCambiata)
            {
                PreviewChanged?.Invoke();
            }
        }

        StatusChanged?.Invoke("Creazione rettangolo non riuscita.");
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
        if (inizio is null || !CoordinateValide(posizione.Mondo))
        {
            return;
        }

        anteprima = posizione.Mondo;
        if (DimensioniValide(inizio.Value, anteprima))
        {
            erroreDimensioniSegnalato = false;
        }
        else
        {
            SegnalaDimensioniNonValide();
        }

        PreviewChanged?.Invoke();
    }

    public void DrawPreview(
        Graphics graphics,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
        if (inizio is null || !DimensioniValide(inizio.Value, anteprima))
        {
            return;
        }

        var minimoX = Math.Min(inizio.Value.X, anteprima.X);
        var massimoX = Math.Max(inizio.Value.X, anteprima.X);
        var minimoY = Math.Min(inizio.Value.Y, anteprima.Y);
        var massimoY = Math.Max(inizio.Value.Y, anteprima.Y);
        var vertici = new[]
        {
            worldToScreen(new CoordinateMondo(minimoX, minimoY)),
            worldToScreen(new CoordinateMondo(massimoX, minimoY)),
            worldToScreen(new CoordinateMondo(massimoX, massimoY)),
            worldToScreen(new CoordinateMondo(minimoX, massimoY))
        };

        using var penna = new Pen(Color.DodgerBlue, 1.5f)
        {
            DashStyle = DashStyle.Dash
        };
        graphics.DrawPolygon(penna, vertici);
    }

    public void Cancel()
    {
        if (inizio is null)
        {
            return;
        }

        inizio = null;
        anteprima = default;
        erroreDimensioniSegnalato = false;
        PreviewChanged?.Invoke();
        StatusChanged?.Invoke("Disegno del rettangolo annullato.");
    }

    private static bool DimensioniValide(CoordinateMondo primo, CoordinateMondo secondo)
    {
        var larghezza = Math.Abs(secondo.X - primo.X);
        var altezza = Math.Abs(secondo.Y - primo.Y);
        return double.IsFinite(larghezza)
            && double.IsFinite(altezza)
            && larghezza >= DistanzaMinimaMondo
            && altezza >= DistanzaMinimaMondo;
    }

    private void SegnalaDimensioniNonValide()
    {
        if (erroreDimensioniSegnalato)
        {
            return;
        }

        erroreDimensioniSegnalato = true;
        StatusChanged?.Invoke(
            $"Larghezza e altezza devono essere almeno {DistanzaMinimaMondo} unità mondo.");
    }

    private static bool CoordinateValide(CoordinateMondo coordinate)
    {
        return double.IsFinite(coordinate.X) && double.IsFinite(coordinate.Y);
    }
}
