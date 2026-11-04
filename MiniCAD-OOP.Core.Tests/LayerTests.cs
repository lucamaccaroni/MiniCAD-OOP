using MiniCAD_OOP.Models;

namespace MiniCAD_OOP.Core.Tests;

public class LayerTests
{
    [Fact]
    public void Costruttore_ConNomeValido_ConservaIlNome()
    {
        var layer = new Layer("Geometria");

        Assert.Equal("Geometria", layer.Nome);
    }

    [Fact]
    public void Costruttore_ImpostaVisibilitaInizialeTrue()
    {
        var layer = new Layer("Geometria");

        Assert.True(layer.Visibile);
    }

    [Fact]
    public void Disattiva_ImpostaVisibilitaFalse()
    {
        var layer = new Layer("Geometria");

        layer.Disattiva();

        Assert.False(layer.Visibile);
    }

    [Fact]
    public void Attiva_ImpostaVisibilitaTrue()
    {
        var layer = new Layer("Geometria");
        layer.Disattiva();

        layer.Attiva();

        Assert.True(layer.Visibile);
    }

    [Fact]
    public void AttivaEDisattiva_PossonoEssereChiamatiRipetutamente()
    {
        var layer = new Layer("Geometria");

        layer.Disattiva();
        layer.Disattiva();
        Assert.False(layer.Visibile);

        layer.Attiva();
        layer.Attiva();
        Assert.True(layer.Visibile);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Costruttore_ConNomeNulloOVuoto_ConservaIlValoreRicevuto(string? nome)
    {
        var layer = new Layer(nome!);

        Assert.Equal(nome, layer.Nome);
    }
}
