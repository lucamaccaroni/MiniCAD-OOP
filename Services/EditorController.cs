using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services.Contracts;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("MiniCAD-OOP.Core.Tests")]

namespace MiniCAD_OOP.Services;

// Coordina le operazioni sul modello. Non conosce la vista: la informa tramite eventi.
public sealed class EditorController : IEditorController
{
    private readonly HashSet<int> idUsati = new();
    private int prossimoId;
    private Layer? layerCorrente;
    private int profonditaOperazioni;
    private bool notificaStatoPendente;

    public EditorController(DocumentoCAD documento)
    {
        ArgumentNullException.ThrowIfNull(documento);
        Documento = documento;
        RegistraIdEsistenti();
    }

    internal EditorController(DocumentoCAD documento, int prossimoId)
        : this(documento)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(prossimoId);
        this.prossimoId = prossimoId;
    }

    public event Action<EditorSnapshot>? StatoCambiato;

    public event Action? Modificato;

    public event Action<bool>? DisponibilitaSelezioneCambiata;

    public event Action<EntitaGeometrica>? EntitaSpostata;

    public event Action? LayerCambiati;

    public event Action<string>? Messaggio;

    public DocumentoCAD Documento { get; }

    public EntitaGeometrica? EntitaSelezionata { get; private set; }

    public EditorSnapshot GetSnapshot()
    {
        var entitaVisibili = Documento.EntitaVisibili.Select(ConvertiEntita).ToArray();
        var layers = Documento.Layers.Select(layer => new LayerViewData(
            layer.Nome,
            layer.Visibile,
            layer.Colore is { } colore ? ConvertiColore(colore) : null)).ToArray();
        var corrente = layerCorrente ?? Documento.Layers.FirstOrDefault();

        return new EditorSnapshot(
            entitaVisibili,
            layers,
            corrente?.Nome,
            EntitaSelezionata?.Id);
    }

    private static EntitaViewData ConvertiEntita(EntitaGeometrica entita)
    {
        var (tipo, vertici) = entita switch
        {
            Punto punto => (TipoEntita.Punto, new[] { new Coordinate2D(punto.X, punto.Y) }),
            Linea linea => (TipoEntita.Linea, new[]
            {
                new Coordinate2D(linea.Inizio.X, linea.Inizio.Y),
                new Coordinate2D(linea.Fine.X, linea.Fine.Y)
            }),
            Triangolo triangolo => (TipoEntita.Triangolo, ConvertiVertici(triangolo.Vertici)),
            Rettangolo rettangolo => (TipoEntita.Rettangolo, ConvertiVertici(rettangolo.Vertici)),
            Quadrato quadrato => (TipoEntita.Quadrato, ConvertiVertici(quadrato.Vertici)),
            _ => throw new InvalidOperationException($"Tipo di entità non supportato: {entita.GetType().Name}.")
        };

        var figura = entita as FiguraGeometrica;

        return EntitaViewData.Crea(
            entita.Id,
            entita.Nome,
            tipo,
            ConvertiColore(entita.ColoreVisualizzato),
            entita.Layer.Nome,
            vertici) with
        {
            Area = figura?.Area(),
            Perimetro = figura?.Perimetro(),
            Lunghezza = (entita as Linea)?.Lunghezza()
        };
    }

    private static Coordinate2D[] ConvertiVertici(IEnumerable<Punto> vertici) =>
        vertici.Select(punto => new Coordinate2D(punto.X, punto.Y)).ToArray();

    private static int ConvertiColore(Colore colore) =>
        colore switch
        {
            Colore.Nero => unchecked((int)0xFF000000),
            Colore.Rosso => unchecked((int)0xFFFF0000),
            Colore.Verde => unchecked((int)0xFF008000),
            Colore.Blu => unchecked((int)0xFF0000FF),
            Colore.Giallo => unchecked((int)0xFFFFD700),
            Colore.Magenta => unchecked((int)0xFFFF00FF),
            Colore.Ciano => unchecked((int)0xFF00FFFF),
            _ => throw new ArgumentOutOfRangeException(nameof(colore))
        };

    // Creato solo se serve, per non modificare un documento vuoto alla costruzione
    public Layer LayerCorrente
    {
        get
        {
            if (layerCorrente is not null)
            {
                return layerCorrente;
            }

            using var operazione = ApriOperazione();
            if (Documento.Layers.Count > 0)
            {
                var esistente = Documento.Layers[0];
                layerCorrente = esistente;
                return esistente;
            }

            var creato = Documento.CreaLayer("Principale");
            layerCorrente = creato;
            SegnalaStatoCambiato();
            return creato;
        }
    }

    public int GeneraId()
    {
        while (idUsati.Contains(prossimoId))
        {
            if (prossimoId == int.MaxValue)
            {
                throw new IdEsauritiException();
            }

            prossimoId++;
        }

        var id = prossimoId;
        idUsati.Add(id);
        if (prossimoId < int.MaxValue)
        {
            prossimoId++;
        }

        return id;
    }

    public bool CreaPunto(Coordinate2D posizione)
    {
        using var operazione = ApriOperazione();
        RegistraIdEsistenti();

        if (!CoordinateValide(posizione))
        {
            return false;
        }

        return CreaEntitaConRollback(idGenerati =>
        {
            var id = GeneraIdTracciato(idGenerati);
            var layer = LayerPerCostruzione();
            return new Punto(id, $"Punto {id}", Colore.Blu, layer, posizione.X, posizione.Y);
        });
    }

    public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine)
    {
        using var operazione = ApriOperazione();
        RegistraIdEsistenti();

        if (!CoordinateValide(inizio) || !CoordinateValide(fine))
        {
            return false;
        }

        if (inizio == fine)
        {
            Segnala("Impossibile creare la linea: gli estremi devono essere distinti.");
            return false;
        }

        return CreaEntitaConRollback(idGenerati =>
        {
            var layer = LayerPerCostruzione();
            var idInizio = GeneraIdTracciato(idGenerati);
            var puntoInizio = new Punto(
                idInizio,
                $"Estremo linea {idInizio}",
                Colore.Blu,
                layer,
                inizio.X,
                inizio.Y);
            var idFine = GeneraIdTracciato(idGenerati);
            var puntoFine = new Punto(
                idFine,
                $"Estremo linea {idFine}",
                Colore.Blu,
                layer,
                fine.X,
                fine.Y);
            var idLinea = GeneraIdTracciato(idGenerati);
            return new Linea(
                idLinea,
                $"Linea {idLinea}",
                Colore.Blu,
                layer,
                puntoInizio,
                puntoFine);
        });
    }

    public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici)
    {
        using var operazione = ApriOperazione();
        RegistraIdEsistenti();

        if (!VerticiValidi(vertici, 3))
        {
            return false;
        }

        return CreaEntitaConRollback(idGenerati =>
        {
            var layer = LayerPerCostruzione();
            var punti = CreaVertici(vertici, "Vertice triangolo", layer, idGenerati);
            var id = GeneraIdTracciato(idGenerati);
            return new Triangolo(id, $"Triangolo {id}", Colore.Blu, layer, punti);
        });
    }

    public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici)
    {
        using var operazione = ApriOperazione();
        RegistraIdEsistenti();

        if (!VerticiValidi(vertici, 4))
        {
            return false;
        }

        return CreaEntitaConRollback(idGenerati =>
        {
            var layer = LayerPerCostruzione();
            var punti = CreaVertici(vertici, "Vertice rettangolo", layer, idGenerati);
            var id = GeneraIdTracciato(idGenerati);
            return new Rettangolo(id, $"Rettangolo {id}", Colore.Blu, layer, punti);
        });
    }

    public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici)
    {
        using var operazione = ApriOperazione();
        RegistraIdEsistenti();

        if (!VerticiValidi(vertici, 4))
        {
            return false;
        }

        return CreaEntitaConRollback(idGenerati =>
        {
            var layer = LayerPerCostruzione();
            var punti = CreaVertici(vertici, "Vertice quadrato", layer, idGenerati);
            var id = GeneraIdTracciato(idGenerati);
            return new Quadrato(id, $"Quadrato {id}", Colore.Blu, layer, punti);
        });
    }

    public void AggiungiEntita(EntitaGeometrica entita)
    {
        using var operazione = ApriOperazione();
        ArgumentNullException.ThrowIfNull(entita);
        if (!VerificaLayerVisibile(entita.Layer))
        {
            return;
        }

        Documento.AggiungiEntita(entita);
        NotificaAggiunta(entita);
    }

    private void NotificaAggiunta(EntitaGeometrica entita)
    {
        SegnalaStatoCambiato();
        Modificato?.Invoke();
        Segnala($"Aggiunta {entita.Nome}. Entità nel documento: {Documento.ContaEntita()}.");
    }

    public void Seleziona(EntitaGeometrica? entita)
    {
        using var operazione = ApriOperazione();
        ImpostaSelezione(entita);
    }

    public bool SelezionaPerId(int? idEntita)
    {
        using var operazione = ApriOperazione();
        if (idEntita is null)
        {
            ImpostaSelezione(null);
            return true;
        }

        var entita = Documento.Entita.FirstOrDefault(candidata => candidata.Id == idEntita.Value);
        if (entita is null || !entita.Layer.Visibile)
        {
            return false;
        }

        ImpostaSelezione(entita);
        return true;
    }

    private void ImpostaSelezione(EntitaGeometrica? entita)
    {
        var cambiata = !ReferenceEquals(EntitaSelezionata, entita);
        var avevaSelezione = EntitaSelezionata is not null;
        EntitaSelezionata = entita;
        if (cambiata)
        {
            SegnalaStatoCambiato();
        }

        Modificato?.Invoke();

        var haSelezione = entita is not null;
        if (avevaSelezione != haSelezione)
        {
            DisponibilitaSelezioneCambiata?.Invoke(haSelezione);
        }
    }

    public bool EliminaSelezionata()
    {
        using var operazione = ApriOperazione();
        if (EntitaSelezionata is not { } entita)
        {
            return false;
        }

        if (!ContieneNelDocumento(entita))
        {
            Seleziona(null);
            Segnala($"{entita.Nome} non è più presente nel documento.");
            return false;
        }

        var eliminata = Documento.EliminaEntita(entita.Id);
        if (eliminata)
        {
            SegnalaStatoCambiato();
        }

        Seleziona(null);
        Segnala(eliminata
            ? $"Eliminata {entita.Nome}."
            : $"{entita.Nome} non è più presente nel documento.");
        return eliminata;
    }

    public void Sposta(EntitaGeometrica entita, double deltaX, double deltaY)
    {
        using var operazione = ApriOperazione();
        ArgumentNullException.ThrowIfNull(entita);

        if (!ReferenceEquals(EntitaSelezionata, entita))
        {
            Segnala("L'entità selezionata non è più disponibile; spostamento non applicato.");
            return;
        }

        if (!ContieneNelDocumento(entita))
        {
            Seleziona(null);
            Segnala("L'entità selezionata non è più nel documento; selezione rimossa.");
            return;
        }

        EseguiSpostamento(entita, deltaX, deltaY, rimuoviSelezioneSeAssente: true);
    }

    public bool SpostaSelezionata(double deltaX, double deltaY)
    {
        using var operazione = ApriOperazione();
        if (EntitaSelezionata is not { } entita)
        {
            return false;
        }

        if (!ContieneNelDocumento(entita) || !entita.Layer.Visibile)
        {
            return false;
        }

        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
        {
            return false;
        }

        return EseguiSpostamento(entita, deltaX, deltaY, rimuoviSelezioneSeAssente: false);
    }

    private bool EseguiSpostamento(
        EntitaGeometrica entita,
        double deltaX,
        double deltaY,
        bool rimuoviSelezioneSeAssente)
    {
        try
        {
            var sostituta = entita.CopiaTraslata(deltaX, deltaY);
            Documento.SostituisciEntita(entita.Id, sostituta);
            EntitaSelezionata = sostituta;
            SegnalaStatoCambiato();
            EntitaSpostata?.Invoke(sostituta);
            Modificato?.Invoke();
            Segnala($"Spostata {sostituta.Nome}.");
            return true;
        }
        catch (ArgumentException errore)
        {
            Modificato?.Invoke();
            Segnala($"Spostamento non applicato: {errore.Message}");
            return false;
        }
        catch (KeyNotFoundException errore)
        {
            if (rimuoviSelezioneSeAssente
                && ReferenceEquals(EntitaSelezionata, entita)
                && !ContieneNelDocumento(entita))
            {
                Seleziona(null);
            }

            Modificato?.Invoke();
            Segnala($"Spostamento non applicato: {errore.Message}");
            return false;
        }
    }

    public void ImpostaLayerCorrente(Layer layer)
    {
        using var operazione = ApriOperazione();
        ArgumentNullException.ThrowIfNull(layer);
        if (!Documento.Layers.Contains(layer))
        {
            throw new ArgumentException("Il layer non appartiene al documento.", nameof(layer));
        }

        var correnteAttuale = layerCorrente ?? Documento.Layers.FirstOrDefault();
        var cambiato = !ReferenceEquals(correnteAttuale, layer);
        layerCorrente = layer;
        if (cambiato)
        {
            SegnalaStatoCambiato();
        }

        NotificaLayer();
    }

    public bool ImpostaLayerCorrentePerNome(string nomeLayer)
    {
        using var operazione = ApriOperazione();
        if (TrovaLayer(nomeLayer) is not { } layer)
        {
            return false;
        }

        ImpostaLayerCorrente(layer);
        return true;
    }

    // Restituisce true se il layer è stato creato
    public bool CreaLayer(string nome)
    {
        using var operazione = ApriOperazione();
        if (string.IsNullOrWhiteSpace(nome))
        {
            Segnala("Scrivi il nome del nuovo layer.");
            return false;
        }

        try
        {
            layerCorrente = Documento.CreaLayer(nome);
        }
        catch (InvalidOperationException errore)
        {
            Segnala(errore.Message);
            return false;
        }

        SegnalaStatoCambiato();
        Segnala($"Creato il layer {LayerCorrente.Nome}.");
        NotificaLayer();
        return true;
    }

    public void ImpostaVisibilita(Layer layer, bool visibile)
    {
        using var operazione = ApriOperazione();
        ArgumentNullException.ThrowIfNull(layer);
        var cambiata = layer.Visibile != visibile;
        if (visibile)
        {
            layer.Attiva();
        }
        else
        {
            layer.Disattiva();
        }

        if (cambiata)
        {
            SegnalaStatoCambiato();
        }

        NotificaLayer();
    }

    public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile)
    {
        using var operazione = ApriOperazione();
        if (TrovaLayer(nomeLayer) is not { } layer)
        {
            return false;
        }

        ImpostaVisibilita(layer, visibile);
        return true;
    }

    public void ImpostaColore(Layer layer, Colore? colore)
    {
        using var operazione = ApriOperazione();
        ArgumentNullException.ThrowIfNull(layer);
        var cambiato = layer.Colore != colore;
        layer.CambiaColore(colore);
        if (cambiato)
        {
            SegnalaStatoCambiato();
        }

        NotificaLayer();
    }

    public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb)
    {
        using var operazione = ApriOperazione();
        if (TrovaLayer(nomeLayer) is not { } layer)
        {
            return false;
        }

        Colore? colore = null;
        if (coloreArgb is { } argb)
        {
            if (!ProvaConvertiColore(argb, out var convertito))
            {
                return false;
            }

            colore = convertito;
        }

        ImpostaColore(layer, colore);
        return true;
    }

    public void AssegnaSelezioneAlLayerCorrente()
    {
        using var operazione = ApriOperazione();
        if (EntitaSelezionata is not { } entita)
        {
            return;
        }

        AssegnaAlLayerCorrente(entita);
    }

    public bool AssegnaSelezionataAlLayerCorrente()
    {
        using var operazione = ApriOperazione();
        if (EntitaSelezionata is not { } entita)
        {
            return false;
        }

        if (!ContieneNelDocumento(entita))
        {
            Seleziona(null);
            return false;
        }

        AssegnaAlLayerCorrente(entita);
        return true;
    }

    private void AssegnaAlLayerCorrente(EntitaGeometrica entita)
    {
        var layer = LayerCorrente;
        var cambiata = AssegnaLayer(entita, layer);
        if (cambiata)
        {
            SegnalaStatoCambiato();
        }

        Segnala($"{entita.Nome} assegnata al layer {layer.Nome}.");
        NotificaLayer();
    }

    private Layer? TrovaLayer(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return null;
        }

        var nomeNormalizzato = nome.Trim();
        return Documento.Layers.FirstOrDefault(layer =>
            string.Equals(layer.Nome, nomeNormalizzato, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ProvaConvertiColore(int coloreArgb, out Colore colore)
    {
        foreach (var candidato in Enum.GetValues<Colore>())
        {
            if (ConvertiColore(candidato) == coloreArgb)
            {
                colore = candidato;
                return true;
            }
        }

        colore = default;
        return false;
    }

    // Un'entità su un layer nascosto non può restare selezionata
    private void NotificaLayer()
    {
        if (EntitaSelezionata is { Layer.Visibile: false })
        {
            Seleziona(null);
        }

        Modificato?.Invoke();
        LayerCambiati?.Invoke();
    }

    private bool ContieneNelDocumento(EntitaGeometrica entita)
    {
        return Documento.Entita.Any(presente => ReferenceEquals(presente, entita));
    }

    private void RegistraIdEsistenti()
    {
        foreach (var entita in Documento.Entita)
        {
            idUsati.Add(entita.Id);

            switch (entita)
            {
                case Linea linea:
                    idUsati.Add(linea.Inizio.Id);
                    idUsati.Add(linea.Fine.Id);
                    break;
                case FiguraGeometrica figura:
                    foreach (var vertice in figura.Vertici)
                    {
                        idUsati.Add(vertice.Id);
                    }

                    break;
            }
        }
    }

    private static bool CoordinateValide(Coordinate2D? coordinate) =>
        coordinate is not null
        && double.IsFinite(coordinate.X)
        && double.IsFinite(coordinate.Y);

    private static bool VerticiValidi(IReadOnlyList<Coordinate2D>? vertici, int numero) =>
        vertici is not null
        && vertici.Count == numero
        && vertici.All(CoordinateValide);

    private bool VerificaLayerVisibile(Layer? layer)
    {
        if (layer is { Visibile: false })
        {
            Segnala("Impossibile creare entità: il layer di destinazione è nascosto.");
            return false;
        }

        return true;
    }

    private bool CreaEntitaConRollback(Func<List<int>, EntitaGeometrica> crea)
    {
        if (!VerificaLayerVisibile(layerCorrente ?? Documento.Layers.FirstOrDefault()))
        {
            return false;
        }

        var prossimoIdPrecedente = prossimoId;
        var idGenerati = new List<int>();
        EntitaGeometrica entita;

        try
        {
            entita = crea(idGenerati);
        }
        catch (ArgumentException)
        {
            RipristinaIdGenerati(idGenerati, prossimoIdPrecedente);
            return false;
        }
        catch (IdEsauritiException)
        {
            RipristinaIdGenerati(idGenerati, prossimoIdPrecedente);
            return false;
        }

        AssegnaLayer(entita, LayerCorrente);

        try
        {
            Documento.AggiungiEntita(entita);
        }
        catch (InvalidOperationException)
        {
            RipristinaIdGenerati(idGenerati, prossimoIdPrecedente);
            return false;
        }

        NotificaAggiunta(entita);
        return true;
    }

    private void RipristinaIdGenerati(List<int> idGenerati, int prossimoIdPrecedente)
    {
        foreach (var id in idGenerati)
        {
            idUsati.Remove(id);
        }

        prossimoId = prossimoIdPrecedente;
    }

    private Layer LayerPerCostruzione() =>
        layerCorrente ?? Documento.Layers.FirstOrDefault() ?? new Layer("Temporaneo");

    private int GeneraIdTracciato(List<int> idGenerati)
    {
        var id = GeneraId();
        idGenerati.Add(id);
        return id;
    }

    private Punto[] CreaVertici(
        IReadOnlyList<Coordinate2D> vertici,
        string nome,
        Layer layer,
        List<int> idGenerati)
    {
        return vertici.Select(vertice =>
        {
            var id = GeneraIdTracciato(idGenerati);
            return new Punto(id, $"{nome} {id}", Colore.Blu, layer, vertice.X, vertice.Y);
        }).ToArray();
    }

    private static bool AssegnaLayer(EntitaGeometrica entita, Layer layer)
    {
        var cambiato = !ReferenceEquals(entita.Layer, layer);
        entita.AssegnaLayer(layer);

        switch (entita)
        {
            case Linea linea:
                cambiato |= !ReferenceEquals(linea.Inizio.Layer, layer);
                cambiato |= !ReferenceEquals(linea.Fine.Layer, layer);
                linea.Inizio.AssegnaLayer(layer);
                linea.Fine.AssegnaLayer(layer);
                break;
            case FiguraGeometrica figura:
                foreach (var vertice in figura.Vertici)
                {
                    cambiato |= !ReferenceEquals(vertice.Layer, layer);
                    vertice.AssegnaLayer(layer);
                }

                break;
        }

        return cambiato;
    }

    private ScopeOperazione ApriOperazione()
    {
        profonditaOperazioni++;
        return new ScopeOperazione(this);
    }

    private void ChiudiOperazione()
    {
        profonditaOperazioni--;
        if (profonditaOperazioni == 0 && notificaStatoPendente)
        {
            EmettiStatoCambiato();
        }
    }

    private void SegnalaStatoCambiato()
    {
        notificaStatoPendente = true;
        if (profonditaOperazioni == 0)
        {
            EmettiStatoCambiato();
        }
    }

    private void EmettiStatoCambiato()
    {
        if (!notificaStatoPendente)
        {
            return;
        }

        notificaStatoPendente = false;
        StatoCambiato?.Invoke(GetSnapshot());
    }

    private void Segnala(string messaggio)
    {
        Messaggio?.Invoke(messaggio);
    }

    private readonly struct ScopeOperazione : IDisposable
    {
        private readonly EditorController controller;

        public ScopeOperazione(EditorController controller)
        {
            this.controller = controller;
        }

        public void Dispose()
        {
            controller.ChiudiOperazione();
        }
    }

    private sealed class IdEsauritiException : InvalidOperationException
    {
        public IdEsauritiException()
            : base("Non sono disponibili altri ID.")
        {
        }
    }
}
