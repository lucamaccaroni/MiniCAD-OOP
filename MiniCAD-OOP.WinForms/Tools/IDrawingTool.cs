using System.Drawing;
using MiniCAD_OOP.Services.Contracts;

namespace MiniCAD_OOP.WinForms.Tools;

public interface IDrawingTool
{
    event Action<string>? StatusChanged;

    void OnMouseDown(PosizionePuntatore posizione);

    void OnMouseMove(PosizionePuntatore posizione);

    void DrawPreview(Graphics graphics, Func<CoordinateMondo, PointF> worldToScreen);

    void Cancel();
}

public interface IPreviewDrawingTool
{
    event Action? PreviewChanged;

    EntitaViewData? EntitaAnteprima => null;
}

public interface IMouseUpDrawingTool
{
    void OnMouseUp(PosizionePuntatore posizione);
}

public interface IMouseCaptureDrawingTool
{
    event Action<bool>? MouseCaptureRequested;
}
