using System.Drawing.Drawing2D;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class LineTool : IDrawingTool, IPreviewDrawingTool
{
    private const double DistanzaMinimaMondo = 0.1;

    private readonly IEditorController controller;
    private CoordinateMondo? inizio;
    private CoordinateMondo anteprima;

    public LineTool(IEditorController controller)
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
            PreviewChanged?.Invoke();
            StatusChanged?.Invoke("Linea: seleziona il secondo estremo. Premi Esc per annullare.");
            return;
        }

        if (!CoordinateValide(inizio.Value))
        {
            StatusChanged?.Invoke("Estremo iniziale non valido. Annulla la linea e riprova.");
            return;
        }

        if (DistanzaInferioreAllaSoglia(inizio.Value, coordinateMondo))
        {
            StatusChanged?.Invoke(
                $"Estremi troppo vicini (minimo {DistanzaMinimaMondo} unità mondo). Seleziona un altro punto o premi Esc.");
            return;
        }

        var creata = controller.CreaLinea(
            new Coordinate2D(inizio.Value.X, inizio.Value.Y),
            new Coordinate2D(coordinateMondo.X, coordinateMondo.Y));
        if (!creata)
        {
            StatusChanged?.Invoke("Creazione linea non riuscita.");
            return;
        }

        inizio = null;
        anteprima = default;
        PreviewChanged?.Invoke();
        StatusChanged?.Invoke("Linea creata.");
    }

    private static bool DistanzaInferioreAllaSoglia(
        CoordinateMondo primo,
        CoordinateMondo secondo)
    {
        var differenzaX = Math.Abs(secondo.X - primo.X);
        var differenzaY = Math.Abs(secondo.Y - primo.Y);
        var scala = Math.Max(differenzaX, differenzaY);

        if (double.IsPositiveInfinity(scala))
        {
            return false;
        }

        if (scala == 0)
        {
            return true;
        }

        if (scala >= DistanzaMinimaMondo)
        {
            return false;
        }

        var xScalato = differenzaX / scala;
        var yScalato = differenzaY / scala;
        var fattoreLunghezza = Math.Sqrt(xScalato * xScalato + yScalato * yScalato);
        return scala < DistanzaMinimaMondo / fattoreLunghezza;
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
        if (inizio is null)
        {
            return;
        }

        if (!CoordinateValide(posizione.Mondo))
        {
            return;
        }

        anteprima = posizione.Mondo;
        PreviewChanged?.Invoke();
    }

    public void DrawPreview(
        Graphics graphics,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
        if (inizio is null)
        {
            return;
        }

        var puntoInizio = worldToScreen(inizio.Value);
        var puntoCorrente = worldToScreen(anteprima);
        using var penna = new Pen(Color.DodgerBlue, 1.5f)
        {
            DashStyle = DashStyle.Dash
        };
        graphics.DrawLine(penna, puntoInizio, puntoCorrente);
        graphics.FillEllipse(
            Brushes.DodgerBlue,
            puntoInizio.X - 4,
            puntoInizio.Y - 4,
            8,
            8);
    }

    public void Cancel()
    {
        if (inizio is null)
        {
            return;
        }

        inizio = null;
        anteprima = default;
        PreviewChanged?.Invoke();
        StatusChanged?.Invoke("Disegno della linea annullato.");
    }

    private static bool CoordinateValide(CoordinateMondo coordinate)
    {
        return double.IsFinite(coordinate.X) && double.IsFinite(coordinate.Y);
    }
}
