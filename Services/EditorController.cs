using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Services;

// Coordina le operazioni sul modello. Non conosce la vista: la informa tramite eventi.
public sealed class EditorController
{
    private readonly HashSet<int> idUsati = new();
    private int prossimoId;
    private Layer? layerCorrente;

    public EditorController(DocumentoCAD documento)
    {
        ArgumentNullException.ThrowIfNull(documento);
        Documento = documento;
        RegistraIdEsistenti();
    }

    public event Action? Modificato;

    public event Action<bool>? DisponibilitaSelezioneCambiata;

    public event Action<EntitaGeometrica>? EntitaSpostata;

    public event Action? LayerCambiati;

    public event Action<string>? Messaggio;

    public DocumentoCAD Documento { get; }

    public EntitaGeometrica? EntitaSelezionata { get; private set; }

    // Creato solo se serve, per non modificare un documento vuoto alla costruzione
    public Layer LayerCorrente =>
        layerCorrente ??= Documento.Layers.Count > 0
            ? Documento.Layers[0]
            : Documento.CreaLayer("Principale");

    public int GeneraId()
    {
        while (idUsati.Contains(prossimoId))
        {
            if (prossimoId == int.MaxValue)
            {
                throw new InvalidOperationException("Non sono disponibili altri ID.");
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

    public void AggiungiEntita(EntitaGeometrica entita)
    {
        Documento.AggiungiEntita(entita);
        Modificato?.Invoke();
        Segnala($"Aggiunta {entita.Nome}. Entità nel documento: {Documento.ContaEntita()}.");
    }

    public void Seleziona(EntitaGeometrica? entita)
    {
        var avevaSelezione = EntitaSelezionata is not null;
        EntitaSelezionata = entita;
        Modificato?.Invoke();

        var haSelezione = entita is not null;
        if (avevaSelezione != haSelezione)
        {
            DisponibilitaSelezioneCambiata?.Invoke(haSelezione);
        }
    }

    public bool EliminaSelezionata()
    {
        if (EntitaSelezionata is not { } entita)
        {
            return false;
        }

        var eliminata = Documento.EliminaEntita(entita.Id);
        Seleziona(null);
        Segnala(eliminata
            ? $"Eliminata {entita.Nome}."
            : $"{entita.Nome} non è più presente nel documento.");
        return eliminata;
    }

    public void Sposta(EntitaGeometrica entita, double deltaX, double deltaY)
    {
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

        try
        {
            var sostituta = entita.CopiaTraslata(deltaX, deltaY);
            Documento.SostituisciEntita(entita.Id, sostituta);
            EntitaSelezionata = sostituta;
            EntitaSpostata?.Invoke(sostituta);
            Modificato?.Invoke();
            Segnala($"Spostata {sostituta.Nome}.");
        }
        catch (ArgumentException errore)
        {
            Modificato?.Invoke();
            Segnala($"Spostamento non applicato: {errore.Message}");
        }
        catch (KeyNotFoundException errore)
        {
            if (ReferenceEquals(EntitaSelezionata, entita) && !ContieneNelDocumento(entita))
            {
                Seleziona(null);
            }

            Modificato?.Invoke();
            Segnala($"Spostamento non applicato: {errore.Message}");
        }
    }

    public void ImpostaLayerCorrente(Layer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (!Documento.Layers.Contains(layer))
        {
            throw new ArgumentException("Il layer non appartiene al documento.", nameof(layer));
        }

        layerCorrente = layer;
        NotificaLayer();
    }

    // Restituisce true se il layer è stato creato
    public bool CreaLayer(string nome)
    {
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

        Segnala($"Creato il layer {LayerCorrente.Nome}.");
        NotificaLayer();
        return true;
    }

    public void ImpostaVisibilita(Layer layer, bool visibile)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (visibile)
        {
            layer.Attiva();
        }
        else
        {
            layer.Disattiva();
        }

        NotificaLayer();
    }

    public void ImpostaColore(Layer layer, Colore? colore)
    {
        ArgumentNullException.ThrowIfNull(layer);
        layer.CambiaColore(colore);
        NotificaLayer();
    }

    public void AssegnaSelezioneAlLayerCorrente()
    {
        if (EntitaSelezionata is not { } entita)
        {
            return;
        }

        entita.AssegnaLayer(LayerCorrente);
        Segnala($"{entita.Nome} assegnata al layer {LayerCorrente.Nome}.");
        NotificaLayer();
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

    private void Segnala(string messaggio)
    {
        Messaggio?.Invoke(messaggio);
    }
}
