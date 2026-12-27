namespace MiniCAD_OOP.Services.Contracts;

/// <summary>Immutable layer view data. ColoreArgb is null when the layer has no override.</summary>
public sealed record LayerViewData(string Nome, bool Visibile, int? ColoreArgb);
