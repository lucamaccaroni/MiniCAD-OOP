using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class SquareToolIntegrationTests
{
    private const uint WmMouseMove = 0x0200;
    private const uint WmLeftButtonDown = 0x0201;
    private const string MessaggioCoordinateNonValide =
        "Coordinate non valide: X e Y devono essere valori finiti.";
    private const string MessaggioSelezioneVertice =
        "Quadrato: seleziona il vertice opposto. Premi Esc per annullare.";
    private const string MessaggioQuadratoCreato = "Quadrato creato.";
    private const string MessaggioCreazioneNonRiuscita =
        "Creazione quadrato non riuscita.";
    private const string MessaggioAnnullamento =
        "Disegno del quadrato annullato.";
    private const string InizioMessaggioSoglia =
        "Il lato del quadrato deve essere almeno ";
    private const string FineMessaggioSoglia = "unità mondo.";
    private static readonly nint MkLeftButton = (nint)0x0001;
    private static readonly PointF[] PuntiPreview =
    {
        new(5, 5),
        new(12, 5),
        new(12, 12),
        new(5, 12)
    };
    private static readonly (double X, double Y)[] CoordinateNonFinite =
    {
        (double.NaN, 0),
        (0, double.NaN),
        (double.PositiveInfinity, 0),
        (0, double.PositiveInfinity),
        (double.NegativeInfinity, 0),
        (0, double.NegativeInfinity)
    };

    [Fact]
    public void CanvasConSquareTool_CreaQuadratoAlSecondoClick()
    {
        EseguiSuThreadSta(VerificaCreazioneQuadratoAttraversoCanvas);
    }

    [Fact]
    public void Canvas_CambiandoStrumentoAnnullaQuadratoIncompletoEAttivaIlPunto()
    {
        EseguiSuThreadSta(VerificaCambioStrumentoDuranteDisegno);
    }

    [Fact]
    public void SquareTool_QuattroVersiTrascinamento_ProduconoStessaGeometriaCanonica()
    {
        EseguiSuThreadSta(VerificaQuattroVersiTrascinamento);
    }

    [Fact]
    public void SquareTool_ConLatoSottoSoglia_NonCreaEConsenteRiprova()
    {
        EseguiSuThreadSta(VerificaSogliaMinima);
    }

    [Fact]
    public void SquareTool_CoordinateNonFiniteAlPrimoClick_NonAcquisisceInizio()
    {
        EseguiSuThreadSta(VerificaCoordinateNonFiniteAlPrimoClick);
    }

    [Fact]
    public void SquareTool_CoordinateNonFiniteAlSecondoClick_NonCreaEntita()
    {
        EseguiSuThreadSta(VerificaCoordinateNonFiniteAlSecondoClick);
    }

    [Fact]
    public void SquareTool_CancelAzzeraStatoEAnteprima()
    {
        EseguiSuThreadSta(VerificaAnnullamento);
    }

    [Fact]
    public void SquareTool_FallimentoController_MantieneStatoEConsenteRiprova()
    {
        EseguiSuThreadSta(VerificaFallimentoController);
    }

    [Fact]
    public void SquareTool_ControllerPropagaEccezioneInattesa_NonNascondeErrore()
    {
        EseguiSuThreadSta(VerificaEccezioneController);
    }

    [Fact]
    public void SquareTool_PreviewChanged_GestisceCicloDiVitaAnteprima()
    {
        EseguiSuThreadSta(VerificaEventiAnteprima);
    }

    [Fact]
    public void SquareTool_DopoSuccesso_ConsenteNuovaCreazione()
    {
        EseguiSuThreadSta(VerificaNuovaCreazioneDopoSuccesso);
    }

    [Fact]
    public void SquareTool_RispettaContrattoArchitetturaleSenzaModel()
    {
        EseguiSuThreadSta(VerificaArchitettura);
    }

    private static void VerificaCreazioneQuadratoAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione quadrato");
        var controller = new EditorController(documento);
        using var canvas = CreaCanvas(controller);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        Assert.Empty(documento.Entita);
        canvas.UsaStrumento(tool);
        var handle = canvas.Handle;

        InviaMouseDown(handle, canvas, 2, 3);

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(MessaggioSelezioneVertice, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        InviaMouseMove(handle, canvas, 6, 8);

        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        var verticiAttesiMondo = new[]
        {
            new CoordinateMondo(2, 3),
            new CoordinateMondo(6, 3),
            new CoordinateMondo(6, 7),
            new CoordinateMondo(2, 7)
        };
        Assert.Equal(verticiAttesiMondo, RilevaCoordinatePreview(tool));

        InviaMouseDown(handle, canvas, 6, 8);

        var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
        Assert.Equal(4, quadrato.Id);
        Assert.Equal("Quadrato 4", quadrato.Nome);
        Assert.Equal(Colore.Blu, quadrato.Colore);
        Assert.Same(controller.LayerCorrente, quadrato.Layer);
        Assert.Equal("Principale", quadrato.Layer.Nome);
        Assert.Equal(4, quadrato.Vertici.Count);
        Assert.Equal(new[] { 0, 1, 2, 3 }, quadrato.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[]
            {
                "Vertice quadrato 0",
                "Vertice quadrato 1",
                "Vertice quadrato 2",
                "Vertice quadrato 3"
            },
            quadrato.Vertici.Select(vertice => vertice.Nome));
        var verticiAttesi = new[]
        {
            new Coordinate2D(2, 3),
            new Coordinate2D(6, 3),
            new Coordinate2D(6, 7),
            new Coordinate2D(2, 7)
        };
        Assert.Equal(
            verticiAttesi,
            quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.All(quadrato.Vertici, vertice =>
        {
            Assert.Equal(Colore.Blu, vertice.Colore);
            Assert.Same(controller.LayerCorrente, vertice.Layer);
        });
        Assert.Equal(16, quadrato.Area());
        Assert.Equal(16, quadrato.Perimetro());
        Assert.Equal(3, anteprime);
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((4, "Quadrato 4", "Quadrato"), (dato.Id, dato.Nome, dato.Tipo));
        Assert.Equal("Principale", dato.NomeLayer);
        Assert.Equal(unchecked((int)0xFF0000FF), dato.ColoreArgb);
        Assert.Equal(verticiAttesi, dato.Vertici);
    }

    private static void VerificaCambioStrumentoDuranteDisegno()
    {
        var documento = new DocumentoCAD("Cambio strumento quadrato");
        var controller = new EditorController(documento);
        using var canvas = CreaCanvas(controller);
        var squareTool = new SquareTool(controller);
        var pointTool = new PointTool(controller);
        var status = new List<string>();
        canvas.StatusChanged += status.Add;

        canvas.UsaStrumento(squareTool);
        var handle = canvas.Handle;
        InviaMouseDown(handle, canvas, 2, 3);
        InviaMouseMove(handle, canvas, 6, 8);

        Assert.Empty(documento.Entita);
        Assert.Equal(4, RilevaCoordinatePreview(squareTool).Count);

        canvas.UsaStrumento(pointTool);

        Assert.Empty(documento.Entita);
        Assert.Empty(RilevaCoordinatePreview(squareTool));
        Assert.Contains("Strumento attivo.", status);

        InviaMouseDown(handle, canvas, 6, 8);

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal(0, punto.Id);
        Assert.Equal("Punto 0", punto.Nome);
        Assert.Contains("Punto creato.", status);
        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((0, "Punto 0", "Punto"), (dato.Id, dato.Nome, dato.Tipo));
    }

    private static void VerificaQuattroVersiTrascinamento()
    {
        var combinazioni = new[]
        {
            (Primo: new CoordinateMondo(2, 3), Secondo: new CoordinateMondo(6, 8)),
            (Primo: new CoordinateMondo(2, 7), Secondo: new CoordinateMondo(7, 3)),
            (Primo: new CoordinateMondo(6, 3), Secondo: new CoordinateMondo(1, 7)),
            (Primo: new CoordinateMondo(6, 7), Secondo: new CoordinateMondo(1, 3))
        };
        var verticiAttesiMondo = new[]
        {
            new CoordinateMondo(2, 3),
            new CoordinateMondo(6, 3),
            new CoordinateMondo(6, 7),
            new CoordinateMondo(2, 7)
        };
        var verticiAttesi = new[]
        {
            new Coordinate2D(2, 3),
            new Coordinate2D(6, 3),
            new Coordinate2D(6, 7),
            new Coordinate2D(2, 7)
        };

        foreach (var (primo, secondo) in combinazioni)
        {
            var documento = new DocumentoCAD(
                $"Trascinamento {primo.X},{primo.Y} -> {secondo.X},{secondo.Y}");
            var controller = new EditorController(documento);
            var tool = new SquareTool(controller);

            tool.OnMouseDown(CreaPosizione(primo.X, primo.Y));
            tool.OnMouseMove(CreaPosizione(secondo.X, secondo.Y));

            Assert.Equal(verticiAttesiMondo, RilevaCoordinatePreview(tool));

            tool.OnMouseDown(CreaPosizione(secondo.X, secondo.Y));

            var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
            Assert.Equal(
                verticiAttesi,
                quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
            Assert.Equal(16, quadrato.Area());
            Assert.Equal(16, quadrato.Perimetro());
            var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
            Assert.Equal(verticiAttesi, dato.Vertici);
        }
    }

    private static void VerificaSogliaMinima()
    {
        foreach (var (deltaX, deltaY) in new[]
        {
            (0.099, 1.0),
            (1.0, 0.099),
            (0.0, 1.0),
            (1.0, 0.0)
        })
        {
            var documento = new DocumentoCAD("Lato sotto soglia");
            var controller = new EditorController(documento);
            var tool = new SquareTool(controller);
            var status = new List<string>();
            var anteprime = 0;
            tool.StatusChanged += status.Add;
            tool.PreviewChanged += () => anteprime++;

            tool.OnMouseDown(CreaPosizione(0, 0));
            tool.OnMouseDown(CreaPosizione(deltaX, deltaY));

            Assert.Empty(documento.Entita);
            Assert.Equal(1, anteprime);
            Assert.Equal(2, status.Count);
            Assert.StartsWith(InizioMessaggioSoglia, status[^1]);
            Assert.EndsWith(FineMessaggioSoglia, status[^1]);
            Assert.Empty(RilevaCoordinatePreview(tool));

            tool.OnMouseDown(CreaPosizione(1, 1));

            var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
            Assert.Equal(4, quadrato.Id);
            Assert.Equal(
                new[]
                {
                    new Coordinate2D(0, 0),
                    new Coordinate2D(1, 0),
                    new Coordinate2D(1, 1),
                    new Coordinate2D(0, 1)
                },
                quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
            Assert.Equal(2, anteprime);
            Assert.Equal(MessaggioQuadratoCreato, status[^1]);
            Assert.Empty(RilevaCoordinatePreview(tool));
        }

        var documentoLimite = new DocumentoCAD("Lato limite");
        var controllerLimite = new EditorController(documentoLimite);
        var toolLimite = new SquareTool(controllerLimite);
        toolLimite.OnMouseDown(CreaPosizione(0, 0));
        toolLimite.OnMouseDown(CreaPosizione(0.1, 0.1));

        var quadratoLimite = Assert.IsType<Quadrato>(Assert.Single(documentoLimite.Entita));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(0.1, 0),
                new Coordinate2D(0.1, 0.1),
                new Coordinate2D(0, 0.1)
            },
            quadratoLimite.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
    }

    private static void VerificaCoordinateNonFiniteAlPrimoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite primo click");
        var controller = new EditorController(documento);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        foreach (var (x, y) in CoordinateNonFinite)
        {
            tool.OnMouseDown(CreaPosizione(x, y));
        }

        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Equal(CoordinateNonFinite.Length, status.Count);
        Assert.All(status, messaggio => Assert.Equal(MessaggioCoordinateNonValide, messaggio));
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 2));

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(MessaggioSelezioneVertice, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(3, 4));

        var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(1, 2),
                new Coordinate2D(3, 2),
                new Coordinate2D(3, 4),
                new Coordinate2D(1, 4)
            },
            quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
    }

    private static void VerificaCoordinateNonFiniteAlSecondoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite secondo click");
        var controller = new EditorController(documento);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        var statusIniziali = status.Count;

        foreach (var (x, y) in CoordinateNonFinite)
        {
            tool.OnMouseDown(CreaPosizione(x, y));
        }

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(CoordinateNonFinite.Length, status.Count - statusIniziali);
        Assert.All(status.Skip(statusIniziali), messaggio =>
            Assert.Equal(MessaggioCoordinateNonValide, messaggio));
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(2, 3));

        var quadrato = Assert.IsType<Quadrato>(Assert.Single(documento.Entita));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0),
                new Coordinate2D(2, 2),
                new Coordinate2D(0, 2)
            },
            quadrato.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.Equal(2, anteprime);
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaAnnullamento()
    {
        var documento = new DocumentoCAD("Annullamento quadrato");
        var controller = new EditorController(documento);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.Cancel();

        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Empty(status);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(0, 0));
        Assert.Equal(1, anteprime);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(2, 2));
        Assert.Equal(2, anteprime);
        Assert.Equal(4, RilevaCoordinatePreview(tool).Count);

        tool.Cancel();

        Assert.Empty(documento.Entita);
        Assert.Equal(3, anteprime);
        Assert.Equal(MessaggioAnnullamento, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(4, 4));

        Assert.Equal(3, anteprime);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 1));

        Assert.Empty(documento.Entita);
        Assert.Equal(4, anteprime);
        Assert.Equal(MessaggioSelezioneVertice, status[^1]);
    }

    private static void VerificaFallimentoController()
    {
        var fake = new FakeController { EsitoCreaQuadrato = false };
        var tool = new SquareTool(fake);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(2, 3));
        Assert.Equal(1, anteprime);
        Assert.Equal(0, fake.ChiamateCreaQuadrato);

        tool.OnMouseDown(CreaPosizione(6, 8));

        var verticiAttesi = new[]
        {
            new Coordinate2D(2, 3),
            new Coordinate2D(6, 3),
            new Coordinate2D(6, 7),
            new Coordinate2D(2, 7)
        };
        var anteprimaAttesa = new[]
        {
            new CoordinateMondo(2, 3),
            new CoordinateMondo(6, 3),
            new CoordinateMondo(6, 7),
            new CoordinateMondo(2, 7)
        };
        Assert.Equal(1, fake.ChiamateCreaQuadrato);
        Assert.Equal(verticiAttesi, fake.UltimiVertici);
        Assert.Equal(MessaggioCreazioneNonRiuscita, status[^1]);
        Assert.DoesNotContain(MessaggioQuadratoCreato, status);
        Assert.Equal(2, anteprime);
        Assert.Equal(anteprimaAttesa, RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(6, 8));

        Assert.Equal(2, fake.ChiamateCreaQuadrato);
        Assert.Equal(verticiAttesi, fake.UltimiVertici);
        Assert.Equal(MessaggioCreazioneNonRiuscita, status[^1]);
        Assert.Equal(2, anteprime);
        Assert.Equal(anteprimaAttesa, RilevaCoordinatePreview(tool));

        fake.EsitoCreaQuadrato = true;
        tool.OnMouseDown(CreaPosizione(6, 8));

        Assert.Equal(3, fake.ChiamateCreaQuadrato);
        Assert.Equal(verticiAttesi, fake.UltimiVertici);
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Equal(3, anteprime);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaEccezioneController()
    {
        var fake = new FakeController
        {
            EccezioneCreaQuadrato = new InvalidOperationException("Errore imprevisto.")
        };
        var tool = new SquareTool(fake);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(2, 3));
        Assert.Equal(1, anteprime);

        var errore = Assert.Throws<InvalidOperationException>(
            () => tool.OnMouseDown(CreaPosizione(6, 8)));

        Assert.Equal("Errore imprevisto.", errore.Message);
        Assert.Equal(1, fake.ChiamateCreaQuadrato);
        Assert.Equal(2, anteprime);
        Assert.Single(status);
        Assert.Equal(MessaggioSelezioneVertice, status[0]);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(2, 3),
                new CoordinateMondo(6, 3),
                new CoordinateMondo(6, 7),
                new CoordinateMondo(2, 7)
            },
            RilevaCoordinatePreview(tool));

        fake.EccezioneCreaQuadrato = null;
        fake.EsitoCreaQuadrato = true;
        tool.OnMouseDown(CreaPosizione(6, 8));

        Assert.Equal(2, fake.ChiamateCreaQuadrato);
        Assert.Equal(3, anteprime);
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaEventiAnteprima()
    {
        var documento = new DocumentoCAD("Anteprima quadrato");
        var controller = new EditorController(documento);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseMove(CreaPosizione(9, 9));

        Assert.Equal(0, anteprime);
        Assert.Empty(status);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(2, 3));

        Assert.Equal(1, anteprime);
        Assert.Equal(MessaggioSelezioneVertice, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(2.05, 3));

        Assert.Equal(2, anteprime);
        Assert.Equal(2, status.Count);
        Assert.StartsWith(InizioMessaggioSoglia, status[^1]);
        Assert.EndsWith(FineMessaggioSoglia, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(2.05, 3.05));

        Assert.Equal(3, anteprime);
        Assert.Equal(2, status.Count);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(6, 8));

        var anteprimaAttesa = new[]
        {
            new CoordinateMondo(2, 3),
            new CoordinateMondo(6, 3),
            new CoordinateMondo(6, 7),
            new CoordinateMondo(2, 7)
        };
        Assert.Equal(4, anteprime);
        Assert.Equal(2, status.Count);
        Assert.Equal(anteprimaAttesa, RilevaCoordinatePreview(tool));

        foreach (var (x, y) in CoordinateNonFinite)
        {
            tool.OnMouseMove(CreaPosizione(x, y));
        }

        Assert.Equal(4, anteprime);
        Assert.Equal(anteprimaAttesa, RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(2.05, 3.05));

        Assert.Equal(5, anteprime);
        Assert.Equal(3, status.Count);
        Assert.StartsWith(InizioMessaggioSoglia, status[^1]);
        Assert.EndsWith(FineMessaggioSoglia, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(6, 8));

        Assert.Equal(6, anteprime);
        Assert.Equal(anteprimaAttesa, RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(6, 8));

        Assert.Equal(7, anteprime);
        Assert.Single(documento.Entita);
        Assert.Equal(4, status.Count);
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaNuovaCreazioneDopoSuccesso()
    {
        var documento = new DocumentoCAD("Nuova creazione quadrato");
        var controller = new EditorController(documento);
        var tool = new SquareTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(2, 3));
        tool.OnMouseMove(CreaPosizione(6, 8));
        tool.OnMouseDown(CreaPosizione(6, 8));

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseMove(CreaPosizione(2, 2));
        tool.OnMouseDown(CreaPosizione(2, 2));

        Assert.Equal(6, anteprime);
        Assert.Equal(2, documento.Entita.Count);
        var primo = Assert.IsType<Quadrato>(documento.Entita.ElementAt(0));
        var secondo = Assert.IsType<Quadrato>(documento.Entita.ElementAt(1));
        Assert.Equal(4, primo.Id);
        Assert.Equal("Quadrato 4", primo.Nome);
        Assert.Equal(9, secondo.Id);
        Assert.Equal("Quadrato 9", secondo.Nome);
        Assert.Equal(Colore.Blu, secondo.Colore);
        Assert.Same(controller.LayerCorrente, secondo.Layer);
        Assert.Equal(new[] { 5, 6, 7, 8 }, secondo.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[]
            {
                "Vertice quadrato 5",
                "Vertice quadrato 6",
                "Vertice quadrato 7",
                "Vertice quadrato 8"
            },
            secondo.Vertici.Select(vertice => vertice.Nome));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(2, 0),
                new Coordinate2D(2, 2),
                new Coordinate2D(0, 2)
            },
            secondo.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.Equal(4, secondo.Area());
        Assert.Equal(8, secondo.Perimetro());
        Assert.Equal(MessaggioQuadratoCreato, status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
        var snapshot = controller.GetSnapshot();
        Assert.Equal(new[] { 4, 9 }, snapshot.EntitaVisibili.Select(dato => dato.Id));
    }

    private static void VerificaArchitettura()
    {
        var tipo = typeof(SquareTool);
        Assert.Contains(typeof(IDrawingTool), tipo.GetInterfaces());
        Assert.Contains(typeof(IPreviewDrawingTool), tipo.GetInterfaces());
        Assert.DoesNotContain(typeof(IEntityCreatingTool), tipo.GetInterfaces());
        Assert.Null(tipo.GetEvent("EntityCreated"));
        Assert.Null(tipo.GetMethod(
            "CreaVertice",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));

        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametro = Assert.Single(costruttore.GetParameters());
        Assert.Equal(typeof(IEditorController), parametro.ParameterType);
        Assert.Throws<ArgumentNullException>(() => new SquareTool(null!));

        var campoController = tipo.GetField(
            "controller",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campoController);
        Assert.Equal(typeof(IEditorController), campoController!.FieldType);

        var tipiMembri = new List<Type>();
        tipiMembri.AddRange(tipo
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(campo => campo.FieldType));
        tipiMembri.AddRange(tipo
            .GetEvents(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(evento => evento.EventHandlerType!));
        tipiMembri.AddRange(tipo
            .GetConstructors()
            .SelectMany(ctor => ctor.GetParameters())
            .Select(parametroCtor => parametroCtor.ParameterType));
        foreach (var metodo in tipo.GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            tipiMembri.Add(metodo.ReturnType);
            tipiMembri.AddRange(metodo.GetParameters().Select(parametroMetodo => parametroMetodo.ParameterType));
        }

        var tipiEspansi = tipiMembri.SelectMany(EspandiTipi).ToArray();
        Assert.DoesNotContain(tipiEspansi, t => t.Namespace == "MiniCAD_OOP.Models");
        Assert.DoesNotContain(
            tipiEspansi,
            t => t.FullName == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(typeof(EditorController), tipiEspansi);
    }

    private static CanvasControl CreaCanvas(EditorController controller)
    {
        return new CanvasControl(controller)
        {
            ClientSize = new Size(320, 320)
        };
    }

    private static PosizionePuntatore CreaPosizione(double x, double y)
    {
        return new PosizionePuntatore(new Point(0, 0), new CoordinateMondo(x, y));
    }

    private static List<CoordinateMondo> RilevaCoordinatePreview(SquareTool tool)
    {
        using var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        var coordinate = new List<CoordinateMondo>();
        tool.DrawPreview(graphics, coordinata =>
        {
            var indice = coordinate.Count;
            coordinate.Add(coordinata);
            return PuntiPreview[indice];
        });

        return coordinate;
    }

    private static IEnumerable<Type> EspandiTipi(Type tipo)
    {
        yield return tipo;

        if (tipo.HasElementType && tipo.GetElementType() is { } elemento)
        {
            foreach (var interno in EspandiTipi(elemento))
            {
                yield return interno;
            }
        }

        if (!tipo.IsGenericType)
        {
            yield break;
        }

        foreach (var argomento in tipo.GetGenericArguments())
        {
            foreach (var interno in EspandiTipi(argomento))
            {
                yield return interno;
            }
        }
    }

    private static void InviaMouseDown(
        nint handle,
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        var posizione = canvas.WorldToScreen(mondoX, mondoY);
        var x = (int)Math.Round(posizione.X);
        var y = (int)Math.Round(posizione.Y);
        SendMessage(
            handle,
            WmLeftButtonDown,
            MkLeftButton,
            CreaCoordinateMouseLParam(x, y));
    }

    private static void InviaMouseMove(
        nint handle,
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        var posizione = canvas.WorldToScreen(mondoX, mondoY);
        var x = (int)Math.Round(posizione.X);
        var y = (int)Math.Round(posizione.Y);
        SendMessage(
            handle,
            WmMouseMove,
            0,
            CreaCoordinateMouseLParam(x, y));
    }

    private static nint CreaCoordinateMouseLParam(int x, int y)
    {
        return (nint)((y << 16) | (x & 0xFFFF));
    }

    private static void EseguiSuThreadSta(Action azione)
    {
        Exception? errore = null;
        var thread = new Thread(() =>
        {
            try
            {
                azione();
            }
            catch (Exception eccezione)
            {
                errore = eccezione;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (errore is not null)
        {
            ExceptionDispatchInfo.Capture(errore).Throw();
        }
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    private static extern nint SendMessage(
        nint hWnd,
        uint message,
        nint wParam,
        nint lParam);

    private sealed class FakeController : IEditorController
    {
        public event Action<EditorSnapshot>? StatoCambiato
        {
            add { }
            remove { }
        }

        public event Action<string>? Messaggio
        {
            add { }
            remove { }
        }

        public bool EsitoCreaQuadrato { get; set; }

        public Exception? EccezioneCreaQuadrato { get; set; }

        public int ChiamateCreaQuadrato { get; private set; }

        public Coordinate2D[]? UltimiVertici { get; private set; }

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici)
        {
            ChiamateCreaQuadrato++;
            UltimiVertici = vertici.ToArray();
            if (EccezioneCreaQuadrato is not null)
            {
                throw EccezioneCreaQuadrato;
            }

            return EsitoCreaQuadrato;
        }

        public EditorSnapshot GetSnapshot() => throw new NotSupportedException();

        public bool CreaPunto(Coordinate2D posizione) => throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) => throw new NotSupportedException();

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) => throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) => throw new NotSupportedException();

        public bool SelezionaPerId(int? idEntita) => throw new NotSupportedException();

        public bool SpostaSelezionata(double deltaX, double deltaY) => throw new NotSupportedException();

        public bool EliminaSelezionata() => throw new NotSupportedException();

        public bool CreaLayer(string nome) => throw new NotSupportedException();

        public bool ImpostaLayerCorrentePerNome(string nomeLayer) => throw new NotSupportedException();

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile) => throw new NotSupportedException();

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb) => throw new NotSupportedException();

        public bool AssegnaSelezionataAlLayerCorrente() => throw new NotSupportedException();
    }
}
