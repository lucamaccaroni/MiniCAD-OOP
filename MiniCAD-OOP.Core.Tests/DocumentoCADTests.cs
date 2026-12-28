using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;

namespace MiniCAD_OOP.Core.Tests;

[Collection("Console")]
public class DocumentoCADTests
{
    [Fact]
    public void Costruttore_ConNomeValido_ConservaIlNome()
    {
        var documento = new DocumentoCAD("Disegno principale");

        Assert.Equal("Disegno principale", documento.Nome);
        Assert.Empty(documento.Entita);
        Assert.Equal(0, documento.ContaEntita());
    }

    [Fact]
    public void Costruttore_ConNomeNullo_LanciaArgumentNullException()
    {
        var errore = Assert.Throws<ArgumentNullException>(() => new DocumentoCAD(null!));

        Assert.Equal("nome", errore.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Costruttore_ConNomeVuotoOSpazi_LanciaArgumentException(string nome)
    {
        var errore = Assert.Throws<ArgumentException>(() => new DocumentoCAD(nome));

        Assert.Equal("nome", errore.ParamName);
    }

    [Fact]
    public void AggiungiEntita_ConEntitaSingolaAggiornaElencoEConteggio()
    {
        var documento = new DocumentoCAD("Disegno");
        var entita = CreaPunto(1, "Primo");

        documento.AggiungiEntita(entita);

        Assert.Same(entita, Assert.Single(documento.Entita));
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void AggiungiEntita_ConPiuEntitaConservaOrdineDiInserimento()
    {
        var documento = new DocumentoCAD("Disegno");
        var primo = CreaPunto(1, "Primo");
        var seconda = CreaPunto(2, "Secondo");
        var terza = new Linea(
            3,
            "Terza",
            Colore.Rosso,
            new Layer("Linee"),
            CreaPunto(4, "Inizio"),
            CreaPunto(5, "Fine"));

        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(seconda);
        documento.AggiungiEntita(terza);

        Assert.Equal(new EntitaGeometrica[] { primo, seconda, terza }, documento.Entita);
        Assert.Equal(3, documento.ContaEntita());
    }

    [Fact]
    public void AggiungiEntita_ConEntitaNulla_LanciaArgumentNullException()
    {
        var documento = new DocumentoCAD("Disegno");

        var errore = Assert.Throws<ArgumentNullException>(
            () => documento.AggiungiEntita(null!));

        Assert.Equal("entita", errore.ParamName);
        Assert.Equal(0, documento.ContaEntita());
    }

    [Fact]
    public void AggiungiEntita_ConIdDuplicato_LanciaInvalidOperationException()
    {
        var documento = new DocumentoCAD("Disegno");
        var esistente = CreaPunto(1, "Esistente");
        documento.AggiungiEntita(esistente);
        var duplicata = CreaPunto(1, "Duplicata");

        Assert.Throws<InvalidOperationException>(() => documento.AggiungiEntita(duplicata));

        Assert.Same(esistente, Assert.Single(documento.Entita));
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void CercaEntita_ConIdEsistenteRestituisceEntitaStessaEIlSuoTipo()
    {
        var documento = new DocumentoCAD("Disegno");
        var entita = new Linea(
            7,
            "Segmento",
            Colore.Verde,
            new Layer("Linee"),
            CreaPunto(8, "Inizio"),
            CreaPunto(9, "Fine"));
        documento.AggiungiEntita(entita);

        var trovata = documento.CercaEntita(7);

        Assert.Same(entita, trovata);
        Assert.IsType<Linea>(trovata);
    }

    [Fact]
    public void CercaEntita_ConIdInesistente_LanciaKeyNotFoundException()
    {
        var documento = new DocumentoCAD("Disegno");

        Assert.Throws<KeyNotFoundException>(() => documento.CercaEntita(7));
    }

    [Fact]
    public void SostituisciEntita_ConIdEsistenteMantienePosizioneEConteggio()
    {
        var documento = new DocumentoCAD("Disegno");
        var prima = CreaPunto(1, "Primo");
        var originale = CreaPunto(2, "Originale");
        var terza = CreaPunto(3, "Terzo");
        var sostituta = new Linea(
            2,
            "Sostituta",
            Colore.Ciano,
            new Layer("Linee"),
            CreaPunto(4, "Inizio"),
            CreaPunto(5, "Fine"));
        documento.AggiungiEntita(prima);
        documento.AggiungiEntita(originale);
        documento.AggiungiEntita(terza);

        documento.SostituisciEntita(2, sostituta);

        Assert.Equal(3, documento.ContaEntita());
        Assert.Same(prima, documento.Entita[0]);
        Assert.Same(sostituta, documento.Entita[1]);
        Assert.Same(terza, documento.Entita[2]);
        Assert.Same(sostituta, documento.CercaEntita(2));
    }

    [Fact]
    public void SostituisciEntita_ConIdNonCorrispondente_LanciaArgumentException()
    {
        var documento = new DocumentoCAD("Disegno");
        documento.AggiungiEntita(CreaPunto(1, "Esistente"));
        var sostituta = CreaPunto(2, "Sostituta");

        var errore = Assert.Throws<ArgumentException>(
            () => documento.SostituisciEntita(1, sostituta));

        Assert.Equal("sostituta", errore.ParamName);
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void SostituisciEntita_ConTargetInesistente_LanciaKeyNotFoundException()
    {
        var documento = new DocumentoCAD("Disegno");
        var sostituta = CreaPunto(1, "Sostituta");

        Assert.Throws<KeyNotFoundException>(() => documento.SostituisciEntita(1, sostituta));
        Assert.Empty(documento.Entita);
    }

    [Fact]
    public void SostituisciEntita_ConIdNegativo_LanciaArgumentOutOfRangeException()
    {
        var documento = new DocumentoCAD("Disegno");
        var sostituta = CreaPunto(1, "Sostituta");

        var errore = Assert.Throws<ArgumentOutOfRangeException>(
            () => documento.SostituisciEntita(-1, sostituta));

        Assert.Equal("id", errore.ParamName);
    }

    [Fact]
    public void SostituisciEntita_ConSostitutaNulla_LanciaArgumentNullException()
    {
        var documento = new DocumentoCAD("Disegno");

        var errore = Assert.Throws<ArgumentNullException>(
            () => documento.SostituisciEntita(1, null!));

        Assert.Equal("sostituta", errore.ParamName);
    }

    [Fact]
    public void EliminaEntita_ConIdEsistenteRestituisceTrueEAggiornaConteggio()
    {
        var documento = new DocumentoCAD("Disegno");
        var entita = CreaPunto(1, "Primo");
        documento.AggiungiEntita(entita);

        var eliminata = documento.EliminaEntita(1);

        Assert.True(eliminata);
        Assert.Empty(documento.Entita);
        Assert.Equal(0, documento.ContaEntita());
    }

    [Fact]
    public void EliminaEntita_ConIdInesistenteRestituisceFalseESenzaModifiche()
    {
        var documento = new DocumentoCAD("Disegno");
        var entita = CreaPunto(1, "Primo");
        documento.AggiungiEntita(entita);

        var eliminata = documento.EliminaEntita(2);

        Assert.False(eliminata);
        Assert.Same(entita, Assert.Single(documento.Entita));
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void Entita_NonConsenteModificheDirette()
    {
        var documento = new DocumentoCAD("Disegno");
        documento.AggiungiEntita(CreaPunto(1, "Primo"));
        var entita = Assert.IsAssignableFrom<IList<EntitaGeometrica>>(documento.Entita);

        Assert.Throws<NotSupportedException>(() => entita.Add(CreaPunto(2, "Secondo")));
        Assert.Equal(1, documento.ContaEntita());
    }

    [Fact]
    public void Entita_RifletteInserimentiSuccessivi()
    {
        var documento = new DocumentoCAD("Disegno");
        var vista = documento.Entita;
        var entita = CreaPunto(1, "Primo");

        documento.AggiungiEntita(entita);

        Assert.Same(entita, Assert.Single(vista));
    }

    [Fact]
    public void Entita_RifletteEliminazioniSuccessive()
    {
        var documento = new DocumentoCAD("Disegno");
        var entita = CreaPunto(1, "Primo");
        documento.AggiungiEntita(entita);
        var vista = documento.Entita;

        Assert.True(documento.EliminaEntita(1));

        Assert.Empty(vista);
    }

    [Fact]
    public void Entita_RifletteSostituzioniSuccessive()
    {
        var documento = new DocumentoCAD("Disegno");
        documento.AggiungiEntita(CreaPunto(1, "Originale"));
        var vista = documento.Entita;
        var sostituta = CreaPunto(1, "Sostituta");

        documento.SostituisciEntita(1, sostituta);

        Assert.Same(sostituta, Assert.Single(vista));
    }

    [Fact]
    public void StampaElenco_StampaDescrizioniDelleEntitaPresenti()
    {
        var documento = new DocumentoCAD("Disegno");
        var primo = CreaPunto(1, "Primo");
        var seconda = CreaPunto(2, "Secondo");
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(seconda);
        using var output = new StringWriter();
        var outputPrecedente = Console.Out;

        try
        {
            Console.SetOut(output);

            documento.StampaElenco();
        }
        finally
        {
            Console.SetOut(outputPrecedente);
        }

        var righe = output.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(new[] { primo.Descrizione(), seconda.Descrizione() }, righe);
    }

    private static Punto CreaPunto(int id, string nome)
    {
        return new Punto(id, nome, Colore.Blu, new Layer("Test"), id, id + 1);
    }

}
