namespace MiniCAD_OOP.Services.Contracts;

/// <summary>
/// Immutable view data. Tipo is one of: "Punto", "Linea", "Triangolo",
/// "Rettangolo", or "Quadrato". ColoreArgb uses 0xAARRGGBB.
/// </summary>
public sealed record EntitaViewData
{
    public EntitaViewData(int id, string nome, string tipo, int coloreArgb,
        string nomeLayer, IEnumerable<Coordinate2D> vertici)
    {
        ArgumentNullException.ThrowIfNull(vertici);
        Id = id;
        Nome = nome;
        Tipo = tipo;
        ColoreArgb = coloreArgb;
        NomeLayer = nomeLayer;
        Vertici = Array.AsReadOnly(vertici.ToArray());
    }

    public int Id { get; }
    public string Nome { get; }
    public string Tipo { get; }
    public int ColoreArgb { get; }
    public string NomeLayer { get; }
    public IReadOnlyList<Coordinate2D> Vertici { get; }

    internal static EntitaViewData Crea(
        int id,
        string nome,
        string tipo,
        int coloreArgb,
        string nomeLayer,
        IEnumerable<Coordinate2D> vertici) =>
        new(id, nome, tipo, coloreArgb, nomeLayer, vertici);
}
