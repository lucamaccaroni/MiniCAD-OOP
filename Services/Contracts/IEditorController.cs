namespace MiniCAD_OOP.Services.Contracts;

/// <summary>Read-only application boundary for obtaining the editor's visible state.</summary>
public interface IEditorController
{
    event Action<EditorSnapshot>? StatoCambiato;

    event Action<string>? Messaggio;

    EditorSnapshot GetSnapshot();

    bool CreaPunto(Coordinate2D posizione);

    bool CreaLinea(Coordinate2D inizio, Coordinate2D fine);

    bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici);

    bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici);

    bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici);

    bool SelezionaPerId(int? idEntita);

    bool SpostaSelezionata(double deltaX, double deltaY);

    bool EliminaSelezionata();

    bool CreaLayer(string nome);

    bool ImpostaLayerCorrentePerNome(string nomeLayer);

    bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile);

    bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb);

    bool AssegnaSelezionataAlLayerCorrente();
}
