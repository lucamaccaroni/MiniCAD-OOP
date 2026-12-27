using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class PointTool : IDrawingTool
{
    private readonly IEditorController controller;

    public PointTool(IEditorController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        this.controller = controller;
    }

    public event Action<string>? StatusChanged;

    public void OnMouseDown(PosizionePuntatore posizione)
    {
        var creato = controller.CreaPunto(
            new Coordinate2D(
                posizione.Mondo.X,
                posizione.Mondo.Y));

        StatusChanged?.Invoke(creato
            ? "Punto creato."
            : "Creazione punto non riuscita.");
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
        StatusChanged?.Invoke("Operazione annullata.");
    }
}
