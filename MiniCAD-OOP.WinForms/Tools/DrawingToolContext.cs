using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.WinForms.Tools;

public sealed class DrawingToolContext
{
    private readonly Func<int> generaId;
    private readonly Func<Layer> layerCorrente;

    public DrawingToolContext(Func<int> generaId, Layer layer, Colore colore = Colore.Blu)
        : this(generaId, () => layer, colore)
    {
        ArgumentNullException.ThrowIfNull(layer);
    }

    public DrawingToolContext(Func<int> generaId, Func<Layer> layerCorrente, Colore colore = Colore.Blu)
    {
        ArgumentNullException.ThrowIfNull(generaId);
        ArgumentNullException.ThrowIfNull(layerCorrente);

        this.generaId = generaId;
        this.layerCorrente = layerCorrente;
        Colore = colore;
    }

    public Layer Layer => layerCorrente();

    public Colore Colore { get; }

    public int GeneraId()
    {
        return generaId();
    }
}
