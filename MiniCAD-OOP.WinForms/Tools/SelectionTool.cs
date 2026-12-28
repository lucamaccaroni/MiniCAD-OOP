using System.Drawing;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class SelectionTool : IDrawingTool
{
    private const double TolleranzaPixel = 7;

    private readonly IEditorController controller;
    private readonly Func<CoordinateMondo, PointF> worldToScreen;

    public SelectionTool(
        IEditorController controller,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(worldToScreen);
        this.controller = controller;
        this.worldToScreen = worldToScreen;
    }

    public event Action<string>? StatusChanged;

    public void OnMouseDown(PosizionePuntatore posizione)
    {
        var snapshot = controller.GetSnapshot();
        EntitaViewData? selezionata = null;
        var tolleranzaQuadrata = TolleranzaPixel * TolleranzaPixel;
        var distanzaMinimaQuadrata = tolleranzaQuadrata;

        for (var indice = snapshot.EntitaVisibili.Count - 1; indice >= 0; indice--)
        {
            var entita = snapshot.EntitaVisibili[indice];
            var distanzaQuadrata = DistanzaQuadrata(entita, posizione.Schermo);
            if (distanzaQuadrata < tolleranzaQuadrata
                && (selezionata is null || distanzaQuadrata < distanzaMinimaQuadrata))
            {
                selezionata = entita;
                distanzaMinimaQuadrata = distanzaQuadrata;
            }
        }

        controller.SelezionaPerId(selezionata?.Id);
        StatusChanged?.Invoke(selezionata is null
            ? "Nessuna entità selezionata."
            : $"Selezionata {selezionata.Nome}.");
    }

    public void OnMouseMove(PosizionePuntatore posizione)
    {
    }

    public void DrawPreview(
        Graphics graphics,
        Func<CoordinateMondo, PointF> worldToScreen)
    {
    }

    public void Cancel()
    {
    }

    private double DistanzaQuadrata(EntitaViewData entita, Point posizione)
    {
        if (entita.Tipo == TipoEntita.Punto)
        {
            if (entita.Vertici.Count == 0)
            {
                return double.PositiveInfinity;
            }

            var punto = entita.Vertici[0];
            return DistanzaPuntoQuadrata(
                posizione,
                Proietta(punto.X, punto.Y));
        }

        if (entita.Tipo == TipoEntita.Linea)
        {
            if (entita.Vertici.Count < 2)
            {
                return double.PositiveInfinity;
            }

            var inizio = entita.Vertici[0];
            var fine = entita.Vertici[1];
            return DistanzaSegmentoQuadrata(
                posizione,
                Proietta(inizio.X, inizio.Y),
                Proietta(fine.X, fine.Y));
        }

        if (entita.Tipo is TipoEntita.Triangolo or TipoEntita.Rettangolo or TipoEntita.Quadrato)
        {
            return DistanzaContornoQuadrata(posizione, entita.Vertici);
        }

        return double.PositiveInfinity;
    }

    private double DistanzaContornoQuadrata(
        Point posizione,
        IReadOnlyList<Coordinate2D> vertici)
    {
        var distanzaMinimaQuadrata = double.PositiveInfinity;

        for (var indice = 0; indice < vertici.Count; indice++)
        {
            var inizio = vertici[indice];
            var fine = vertici[(indice + 1) % vertici.Count];
            var distanzaQuadrata = DistanzaSegmentoQuadrata(
                posizione,
                Proietta(inizio.X, inizio.Y),
                Proietta(fine.X, fine.Y));
            distanzaMinimaQuadrata = Math.Min(distanzaMinimaQuadrata, distanzaQuadrata);
        }

        return distanzaMinimaQuadrata;
    }

    private PointF Proietta(double x, double y)
    {
        return worldToScreen(new CoordinateMondo(x, y));
    }

    private static double DistanzaPuntoQuadrata(Point primo, PointF secondo)
    {
        if (!float.IsFinite(secondo.X) || !float.IsFinite(secondo.Y))
        {
            return double.PositiveInfinity;
        }

        var differenzaX = (double)primo.X - secondo.X;
        var differenzaY = (double)primo.Y - secondo.Y;
        return differenzaX * differenzaX + differenzaY * differenzaY;
    }

    private static double DistanzaSegmentoQuadrata(Point punto, PointF inizio, PointF fine)
    {
        if (!float.IsFinite(inizio.X) || !float.IsFinite(inizio.Y)
            || !float.IsFinite(fine.X) || !float.IsFinite(fine.Y))
        {
            return double.PositiveInfinity;
        }

        var differenzaX = (double)fine.X - inizio.X;
        var differenzaY = (double)fine.Y - inizio.Y;
        var lunghezzaQuadrata = differenzaX * differenzaX + differenzaY * differenzaY;

        if (!double.IsFinite(lunghezzaQuadrata))
        {
            return double.PositiveInfinity;
        }

        if (lunghezzaQuadrata == 0)
        {
            return DistanzaPuntoQuadrata(punto, inizio);
        }

        var proiezione = (((double)punto.X - inizio.X) * differenzaX
            + ((double)punto.Y - inizio.Y) * differenzaY) / lunghezzaQuadrata;
        proiezione = Math.Clamp(proiezione, 0, 1);

        var puntoVicinoX = inizio.X + proiezione * differenzaX;
        var puntoVicinoY = inizio.Y + proiezione * differenzaY;
        var distanzaX = (double)punto.X - puntoVicinoX;
        var distanzaY = (double)punto.Y - puntoVicinoY;
        return distanzaX * distanzaX + distanzaY * distanzaY;
    }
}
