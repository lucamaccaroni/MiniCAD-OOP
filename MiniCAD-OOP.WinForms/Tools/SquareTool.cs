using System.Drawing.Drawing2D;
using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class SquareTool : IDrawingTool, IEntityCreatingTool, IPreviewDrawingTool
{
    private const double DistanzaMinimaMondo = 0.1;

    private readonly DrawingToolContext context;
    private CoordinateMondo? inizio;
    private CoordinateMondo anteprima;
    private bool erroreDimensioniSegnalato;

    public SquareTool(DrawingToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        this.context = context;
    }

    public event Action<EntitaGeometrica>? EntityCreated;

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
            StatusChanged?.Invoke("Quadrato: seleziona il vertice opposto. Premi Esc per annullare.");
            return;
        }

        if (!ProvaCalcolaVertici(inizio.Value, coordinateMondo, out var vertici))
        {
            SegnalaDimensioniNonValide();
            return;
        }

        try
        {
            var verticiQuadrato = vertici
                .Select(coordinate => CreaVertice(coordinate.X, coordinate.Y))
                .ToArray();
            var idQuadrato = context.GeneraId();
            var quadrato = new Quadrato(
                idQuadrato,
                $"Quadrato {idQuadrato}",
                context.Colore,
                context.Layer,
                verticiQuadrato);

            inizio = null;
            anteprima = default;
            erroreDimensioniSegnalato = false;
            PreviewChanged?.Invoke();
            EntityCreated?.Invoke(quadrato);
            StatusChanged?.Invoke($"Creato {quadrato.Nome}.");
        }
        catch (ArgumentException errore)
        {
            StatusChanged?.Invoke($"Quadrato non valido: {errore.Message}");
        }
        catch (InvalidOperationException errore)
        {
            StatusChanged?.Invoke($"Quadrato non creato: {errore.Message}");
        }
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
        if (inizio is null || !CoordinateValide(posizione.Mondo))
        {
            return;
        }

        anteprima = posizione.Mondo;
        if (ProvaCalcolaVertici(inizio.Value, anteprima, out _))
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
        if (inizio is null
            || !ProvaCalcolaVertici(inizio.Value, anteprima, out var vertici))
        {
            return;
        }

        var verticiSchermo = vertici
            .Select(coordinate => worldToScreen(coordinate))
            .ToArray();
        using var penna = new Pen(Color.DodgerBlue, 1.5f)
        {
            DashStyle = DashStyle.Dash
        };
        graphics.DrawPolygon(penna, verticiSchermo);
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
        StatusChanged?.Invoke("Disegno del quadrato annullato.");
    }

    private Punto CreaVertice(double x, double y)
    {
        var id = context.GeneraId();
        return new Punto(
            id,
            $"Vertice quadrato {id}",
            context.Colore,
            context.Layer,
            x,
            y);
    }

    private static bool ProvaCalcolaVertici(
        CoordinateMondo primo,
        CoordinateMondo teorico,
        out CoordinateMondo[] vertici)
    {
        vertici = Array.Empty<CoordinateMondo>();
        if (!CoordinateValide(primo) || !CoordinateValide(teorico))
        {
            return false;
        }

        var deltaX = teorico.X - primo.X;
        var deltaY = teorico.Y - primo.Y;
        var larghezzaTeorica = Math.Abs(deltaX);
        var altezzaTeorica = Math.Abs(deltaY);
        var lato = Math.Min(larghezzaTeorica, altezzaTeorica);
        if (!double.IsFinite(larghezzaTeorica)
            || !double.IsFinite(altezzaTeorica)
            || lato < DistanzaMinimaMondo)
        {
            return false;
        }

        var xOpposto = primo.X + (deltaX < 0 ? -lato : lato);
        var yOpposto = primo.Y + (deltaY < 0 ? -lato : lato);
        var larghezza = Math.Abs(xOpposto - primo.X);
        var altezza = Math.Abs(yOpposto - primo.Y);
        if (!double.IsFinite(xOpposto)
            || !double.IsFinite(yOpposto)
            || !double.IsFinite(larghezza)
            || !double.IsFinite(altezza)
            || larghezza < DistanzaMinimaMondo
            || altezza < DistanzaMinimaMondo)
        {
            return false;
        }

        var minimoX = Math.Min(primo.X, xOpposto);
        var massimoX = Math.Max(primo.X, xOpposto);
        var minimoY = Math.Min(primo.Y, yOpposto);
        var massimoY = Math.Max(primo.Y, yOpposto);
        vertici =
        [
            new CoordinateMondo(minimoX, minimoY),
            new CoordinateMondo(massimoX, minimoY),
            new CoordinateMondo(massimoX, massimoY),
            new CoordinateMondo(minimoX, massimoY)
        ];
        return true;
    }

    private void SegnalaDimensioniNonValide()
    {
        if (erroreDimensioniSegnalato)
        {
            return;
        }

        erroreDimensioniSegnalato = true;
        StatusChanged?.Invoke(
            $"Il lato del quadrato deve essere almeno {DistanzaMinimaMondo} unità mondo.");
    }

    private static bool CoordinateValide(CoordinateMondo coordinate)
    {
        return double.IsFinite(coordinate.X) && double.IsFinite(coordinate.Y);
    }
}
