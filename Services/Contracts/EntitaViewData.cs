namespace MiniCAD_OOP.Services.Contracts;

/// <summary>
/// Immutable view data. Tipo is a <see cref="TipoEntita"/> value.
/// ColoreArgb uses 0xAARRGGBB.
/// </summary>
public sealed record EntitaViewData
{
    public EntitaViewData(int id, string nome, TipoEntita tipo, int coloreArgb,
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
    public TipoEntita Tipo { get; }
    public int ColoreArgb { get; }
    public string NomeLayer { get; }
    public IReadOnlyList<Coordinate2D> Vertici { get; }

    // Valorizzate solo per le figure: punto e linea non hanno area né perimetro
    public double? Area { get; init; }
    public double? Perimetro { get; init; }

    // Valorizzata solo per la linea
    public double? Lunghezza { get; init; }

    internal static EntitaViewData Crea(
        int id,
        string nome,
        TipoEntita tipo,
        int coloreArgb,
        string nomeLayer,
        IEnumerable<Coordinate2D> vertici) =>
        new(id, nome, tipo, coloreArgb, nomeLayer, vertici);
}
