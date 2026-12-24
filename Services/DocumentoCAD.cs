using MiniCAD_OOP.Models;
using System.Collections.ObjectModel;

namespace MiniCAD_OOP.Services;

public class DocumentoCAD
{
    private readonly List<EntitaGeometrica> entita = new();
    private readonly ReadOnlyCollection<EntitaGeometrica> vistaEntita;

    public DocumentoCAD(string nome)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        Nome = nome;
        vistaEntita = entita.AsReadOnly();
    }

    public string Nome { get; }

    private readonly List<Layer> layers = new();

    public IReadOnlyList<Layer> Layers => layers;

    public IReadOnlyList<EntitaGeometrica> Entita => vistaEntita;
    public IEnumerable<EntitaGeometrica> EntitaVisibili =>
    entita.Where(e => e.Layer.Visibile);

    public void AggiungiEntita(EntitaGeometrica entita)
    {
        ArgumentNullException.ThrowIfNull(entita);

        if (this.entita.Any(esistente => esistente.Id == entita.Id))
        {
            throw new InvalidOperationException($"Esiste già un'entità con ID {entita.Id}.");
        }

        this.entita.Add(entita);
        RegistraLayer(entita.Layer);
    }

    public Layer CreaLayer(string nome, Colore? colore = null)
    {
        var layer = new Layer(nome?.Trim()!, colore);
        if (layers.Any(esistente => string.Equals(esistente.Nome, layer.Nome, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Esiste già un layer di nome {layer.Nome}.");
        }

        layers.Add(layer);
        return layer;
    }

    private void RegistraLayer(Layer layer)
    {
        if (!layers.Contains(layer))
        {
            layers.Add(layer);
        }
    }

    public bool EliminaEntita(int id)
    {
        var indice = entita.FindIndex(entita => entita.Id == id);
        if (indice < 0)
        {
            return false;
        }

        entita.RemoveAt(indice);
        return true;
    }

    public void SostituisciEntita(int id, EntitaGeometrica sostituta)
    {
        ArgumentNullException.ThrowIfNull(sostituta);

        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "L'ID non può essere negativo.");
        }

        if (sostituta.Id != id)
        {
            throw new ArgumentException(
                "L'ID della sostituta deve corrispondere all'ID dell'entità da sostituire.",
                nameof(sostituta));
        }

        var indice = entita.FindIndex(esistente => esistente.Id == id);
        if (indice < 0)
        {
            throw new KeyNotFoundException($"Non esiste un'entità con ID {id}.");
        }

        entita[indice] = sostituta;
        RegistraLayer(sostituta.Layer);
    }

    public EntitaGeometrica CercaEntita(int id)
    {
        return entita.Find(entita => entita.Id == id)
            ?? throw new KeyNotFoundException($"Non esiste un'entità con ID {id}.");
    }

    public void StampaElenco()
    {
        foreach (var entita in this.entita)
        {
            Console.WriteLine(entita.Descrizione());
        }
    }

    public int ContaEntita()
    {
        return entita.Count;
    }
}
