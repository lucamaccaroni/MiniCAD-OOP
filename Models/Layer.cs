namespace MiniCAD_OOP.Models;

public class Layer
{
    public Layer(string nome, Colore? colore = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        Nome = nome;
        CambiaColore(colore);
        Visibile = true;
    }

    public string Nome { get; }

    public bool Visibile { get; private set; }

    // null: ogni entità del layer mantiene il proprio colore
    public Colore? Colore { get; private set; }

    public void Attiva()
    {
        Visibile = true;
    }

    public void Disattiva()
    {
        Visibile = false;
    }

    public void CambiaColore(Colore? colore)
    {
        if (colore is { } valore && !Enum.IsDefined(valore))
        {
            throw new ArgumentOutOfRangeException(nameof(colore), "Il colore specificato non è valido.");
        }

        Colore = colore;
    }
}
