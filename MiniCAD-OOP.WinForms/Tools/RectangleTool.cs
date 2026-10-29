using System.Drawing.Drawing2D;
using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class RectangleTool : IDrawingTool, IEntityCreatingTool, IPreviewDrawingTool
{
    private const double DistanzaMinimaMondo = 0.1;

    private readonly DrawingToolContext context;
    private CoordinateMondo? inizio;
    private CoordinateMondo anteprima;
    private bool erroreDimensioniSegnalato;

    public RectangleTool(DrawingToolContext context)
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
            StatusChanged?.Invoke("Rettangolo: seleziona l'angolo opposto. Premi Esc per annullare.");
            return;
        }

        if (!DimensioniValide(inizio.Value, coordinateMondo))
        {
            SegnalaDimensioniNonValide();
            return;
        }

        var minimoX = Math.Min(inizio.Value.X, coordinateMondo.X);
        var massimoX = Math.Max(inizio.Value.X, coordinateMondo.X);
        var minimoY = Math.Min(inizio.Value.Y, coordinateMondo.Y);
        var massimoY = Math.Max(inizio.Value.Y, coordinateMondo.Y);

        try
        {
            var verticeInferioreSinistro = CreaVertice(minimoX, minimoY);
            var verticeInferioreDestro = CreaVertice(massimoX, minimoY);
            var verticeSuperioreDestro = CreaVertice(massimoX, massimoY);
            var verticeSuperioreSinistro = CreaVertice(minimoX, massimoY);
            var idRettangolo = context.GeneraId();
            var rettangolo = new Rettangolo(
                idRettangolo,
                $"Rettangolo {idRettangolo}",
                context.Colore,
                context.Layer,
                new[]
                {
                    verticeInferioreSinistro,
                    verticeInferioreDestro,
                    verticeSuperioreDestro,
                    verticeSuperioreSinistro
                });

            inizio = null;
            anteprima = default;
            erroreDimensioniSegnalato = false;
            PreviewChanged?.Invoke();
            EntityCreated?.Invoke(rettangolo);
            StatusChanged?.Invoke($"Creato {rettangolo.Nome}.");
        }
        catch (ArgumentException errore)
        {
            StatusChanged?.Invoke($"Rettangolo non valido: {errore.Message}");
        }
        catch (InvalidOperationException errore)
        {
            StatusChanged?.Invoke($"Rettangolo non creato: {errore.Message}");
        }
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

    private Punto CreaVertice(double x, double y)
    {
        var id = context.GeneraId();
        return new Punto(
            id,
            $"Vertice rettangolo {id}",
            context.Colore,
            context.Layer,
            x,
            y);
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
