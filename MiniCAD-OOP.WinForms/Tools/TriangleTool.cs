using System.Drawing.Drawing2D;
using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class TriangleTool : IDrawingTool, IEntityCreatingTool, IPreviewDrawingTool
{
    private const double TolleranzaDirezionale = 1e-12;

    private readonly DrawingToolContext context;
    private CoordinateMondo? primoVertice;
    private CoordinateMondo? secondoVertice;
    private CoordinateMondo anteprima;

    public TriangleTool(DrawingToolContext context)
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

        if (primoVertice is null)
        {
            primoVertice = coordinateMondo;
            anteprima = coordinateMondo;
            PreviewChanged?.Invoke();
            StatusChanged?.Invoke("Triangolo: seleziona il secondo vertice. Premi Esc per annullare.");
            return;
        }

        if (secondoVertice is null)
        {
            if (StessoPunto(primoVertice.Value, coordinateMondo))
            {
                StatusChanged?.Invoke("I vertici del triangolo devono essere distinti.");
                return;
            }

            secondoVertice = coordinateMondo;
            anteprima = coordinateMondo;
            PreviewChanged?.Invoke();
            StatusChanged?.Invoke("Triangolo: seleziona il terzo vertice.");
            return;
        }

        anteprima = coordinateMondo;
        if (!TriangoloValido(primoVertice.Value, secondoVertice.Value, coordinateMondo))
        {
            PreviewChanged?.Invoke();
            StatusChanged?.Invoke(
                "I vertici devono essere distinti e non allineati. Seleziona un altro terzo vertice.");
            return;
        }

        try
        {
            var vertici = new[]
            {
                CreaVertice(primoVertice.Value),
                CreaVertice(secondoVertice.Value),
                CreaVertice(coordinateMondo)
            };
            var idTriangolo = context.GeneraId();
            var triangolo = new Triangolo(
                idTriangolo,
                $"Triangolo {idTriangolo}",
                context.Colore,
                context.Layer,
                vertici);

            Reset();
            EntityCreated?.Invoke(triangolo);
            StatusChanged?.Invoke($"Creato {triangolo.Nome}.");
        }
        catch (ArgumentException errore)
        {
            StatusChanged?.Invoke($"Triangolo non valido: {errore.Message}");
        }
        catch (InvalidOperationException errore)
        {
            StatusChanged?.Invoke($"Triangolo non creato: {errore.Message}");
        }
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
        if (primoVertice is null || !CoordinateValide(posizione.Mondo))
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
        if (primoVertice is null)
        {
            return;
        }

        using var penna = new Pen(Color.DodgerBlue, 1.5f)
        {
            DashStyle = DashStyle.Dash
        };

        var primoSchermo = worldToScreen(primoVertice.Value);
        if (secondoVertice is null)
        {
            graphics.FillEllipse(
                Brushes.DodgerBlue,
                primoSchermo.X - 4,
                primoSchermo.Y - 4,
                8,
                8);
            return;
        }

        var verticiSchermo = new[]
        {
            primoSchermo,
            worldToScreen(secondoVertice.Value),
            worldToScreen(anteprima)
        };
        graphics.DrawPolygon(penna, verticiSchermo);
    }

    public void Cancel()
    {
        if (primoVertice is null)
        {
            return;
        }

        Reset();
        StatusChanged?.Invoke("Disegno del triangolo annullato.");
    }

    private Punto CreaVertice(CoordinateMondo coordinate)
    {
        var id = context.GeneraId();
        return new Punto(
            id,
            $"Vertice triangolo {id}",
            context.Colore,
            context.Layer,
            coordinate.X,
            coordinate.Y);
    }

    private void Reset()
    {
        primoVertice = null;
        secondoVertice = null;
        anteprima = default;
        PreviewChanged?.Invoke();
    }

    private static bool TriangoloValido(
        CoordinateMondo primo,
        CoordinateMondo secondo,
        CoordinateMondo terzo)
    {
        if (StessoPunto(primo, secondo)
            || StessoPunto(primo, terzo)
            || StessoPunto(secondo, terzo))
        {
            return false;
        }

        var primoLato = VettoreNormalizzato(primo, secondo);
        var secondoLato = VettoreNormalizzato(primo, terzo);
        if (primoLato is null || secondoLato is null)
        {
            return false;
        }

        var prodottoVettoriale = primoLato.Value.X * secondoLato.Value.Y
            - primoLato.Value.Y * secondoLato.Value.X;
        return Math.Abs(prodottoVettoriale) > TolleranzaDirezionale;
    }

    private static (double X, double Y)? VettoreNormalizzato(
        CoordinateMondo inizio,
        CoordinateMondo fine)
    {
        var x = fine.X - inizio.X;
        var y = fine.Y - inizio.Y;
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            var scalaCoordinate = Math.Max(
                Math.Max(Math.Abs(inizio.X), Math.Abs(inizio.Y)),
                Math.Max(Math.Abs(fine.X), Math.Abs(fine.Y)));
            x = fine.X / scalaCoordinate - inizio.X / scalaCoordinate;
            y = fine.Y / scalaCoordinate - inizio.Y / scalaCoordinate;
        }

        var scalaVettore = Math.Max(Math.Abs(x), Math.Abs(y));
        if (!double.IsFinite(scalaVettore) || scalaVettore == 0)
        {
            return null;
        }

        x /= scalaVettore;
        y /= scalaVettore;
        var lunghezza = Math.Sqrt(x * x + y * y);
        return (x / lunghezza, y / lunghezza);
    }

    private static bool StessoPunto(CoordinateMondo primo, CoordinateMondo secondo)
    {
        return primo.X == secondo.X && primo.Y == secondo.Y;
    }

    private static bool CoordinateValide(CoordinateMondo coordinate)
    {
        return double.IsFinite(coordinate.X) && double.IsFinite(coordinate.Y);
    }
}
