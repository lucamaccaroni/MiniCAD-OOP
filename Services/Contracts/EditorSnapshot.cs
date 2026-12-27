namespace MiniCAD_OOP.Services.Contracts;

/// <summary>Immutable, detached representation of the editor state.</summary>
public sealed record EditorSnapshot
{
    public EditorSnapshot(
        IEnumerable<EntitaViewData> entitaVisibili,
        IEnumerable<LayerViewData> layers,
        string? nomeLayerCorrente,
        int? idEntitaSelezionata)
    {
        ArgumentNullException.ThrowIfNull(entitaVisibili);
        ArgumentNullException.ThrowIfNull(layers);
        EntitaVisibili = Array.AsReadOnly(entitaVisibili.ToArray());
        Layers = Array.AsReadOnly(layers.ToArray());
        NomeLayerCorrente = nomeLayerCorrente;
        IdEntitaSelezionata = idEntitaSelezionata;
    }

    public IReadOnlyList<EntitaViewData> EntitaVisibili { get; }
    public IReadOnlyList<LayerViewData> Layers { get; }
    public string? NomeLayerCorrente { get; }
    public int? IdEntitaSelezionata { get; }
}
