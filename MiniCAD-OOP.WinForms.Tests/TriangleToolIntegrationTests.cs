using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class TriangleToolIntegrationTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private const string MessaggioCoordinateNonValide =
        "Coordinate non valide: X e Y devono essere valori finiti.";
    private const string MessaggioTerzoNonValido =
        "I vertici devono essere distinti e non allineati. Seleziona un altro terzo vertice.";
    private static readonly nint MkLeftButton = (nint)0x0001;
    private static readonly PointF[] PuntiPreview =
    {
        new(5, 5),
        new(12, 5),
        new(8, 13)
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
    public void CanvasConTriangleTool_CreaTriangoloCompletoTramiteController()
    {
        EseguiSuSta(VerificaCreazioneTriangoloAttraversoCanvas);
    }

    [Fact]
    public void TriangleTool_SecondoVerticeCoincidente_NonAvanzaEConsenteRiprova()
    {
        EseguiSuSta(VerificaSecondoVerticeCoincidente);
    }

    [Fact]
    public void TriangleTool_TerzoVerticeCoincidenteConPrimo_NonCreaEConsenteRiprova()
    {
        EseguiSuSta(() => VerificaTerzoNonValido(new CoordinateMondo(0, 0)));
    }

    [Fact]
    public void TriangleTool_TerzoVerticeCoincidenteConSecondo_NonCreaEConsenteRiprova()
    {
        EseguiSuSta(() => VerificaTerzoNonValido(new CoordinateMondo(4, 0)));
    }

    [Fact]
    public void TriangleTool_TerzoVerticeAllineato_NonCreaEConsenteRiprova()
    {
        EseguiSuSta(() => VerificaTerzoNonValido(new CoordinateMondo(2, 0)));
    }

    [Fact]
    public void TriangleTool_CoordinateNonFiniteSulPrimoClick_NonAcquisisceVertice()
    {
        EseguiSuSta(VerificaCoordinateNonFiniteSulPrimoClick);
    }

    [Fact]
    public void TriangleTool_CoordinateNonFiniteSulSecondoClick_NonAcquisisceSecondoVertice()
    {
        EseguiSuSta(VerificaCoordinateNonFiniteSulSecondoClick);
    }

    [Fact]
    public void TriangleTool_CoordinateNonFiniteSulTerzoClick_NonCreaEntita()
    {
        EseguiSuSta(VerificaCoordinateNonFiniteSulTerzoClick);
    }

    [Fact]
    public void TriangleTool_CancelDopoPrimoClick_AzzeraAnteprima()
    {
        EseguiSuSta(VerificaAnnullamentoDopoPrimoClick);
    }

    [Fact]
    public void TriangleTool_CancelDopoSecondoClick_AzzeraAnteprima()
    {
        EseguiSuSta(VerificaAnnullamentoDopoSecondoClick);
    }

    [Fact]
    public void TriangleTool_FallimentoController_MantieneStatoEConsenteRiprova()
    {
        EseguiSuSta(VerificaFallimentoController);
    }

    [Fact]
    public void TriangleTool_PreviewChanged_GestisceCicloDiVitaAnteprima()
    {
        EseguiSuSta(VerificaEventiAnteprima);
    }

    [Fact]
    public void TriangleTool_RispettaContrattoArchitetturaleSenzaModel()
    {
        EseguiSuSta(VerificaArchitettura);
    }

    private static void VerificaCreazioneTriangoloAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione triangolo");
        var controller = new EditorController(documento);
        using var canvas = new CanvasControl(controller)
        {
            ClientSize = new Size(320, 320)
        };
        var tool = new TriangleTool(controller);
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
        Assert.Equal(
            "Triangolo: seleziona il secondo vertice. Premi Esc per annullare.",
            status[^1]);

        InviaMouseDown(handle, canvas, 6, 3);

        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal("Triangolo: seleziona il terzo vertice.", status[^1]);

        InviaMouseDown(handle, canvas, 2, 7);

        var triangolo = Assert.IsType<Triangolo>(Assert.Single(documento.Entita));
        Assert.Equal(3, triangolo.Id);
        Assert.Equal("Triangolo 3", triangolo.Nome);
        Assert.Equal(Colore.Blu, triangolo.Colore);
        Assert.Same(controller.LayerCorrente, triangolo.Layer);
        Assert.Equal("Principale", triangolo.Layer.Nome);
        Assert.Equal(3, triangolo.Vertici.Count);
        Assert.Equal(new[] { 0, 1, 2 }, triangolo.Vertici.Select(vertice => vertice.Id));
        Assert.Equal(
            new[] { "Vertice triangolo 0", "Vertice triangolo 1", "Vertice triangolo 2" },
            triangolo.Vertici.Select(vertice => vertice.Nome));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(2, 3),
                new Coordinate2D(6, 3),
                new Coordinate2D(2, 7)
            },
            triangolo.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
        Assert.All(triangolo.Vertici, vertice =>
        {
            Assert.Equal(Colore.Blu, vertice.Colore);
            Assert.Same(controller.LayerCorrente, vertice.Layer);
        });
        Assert.Equal(3, anteprime);
        Assert.Equal("Triangolo creato.", status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((3, "Triangolo 3", "Triangolo"), (dato.Id, dato.Nome, dato.Tipo));
        Assert.Equal(
            new[]
            {
                new Coordinate2D(2, 3),
                new Coordinate2D(6, 3),
                new Coordinate2D(2, 7)
            },
            dato.Vertici);
    }

    private static void VerificaSecondoVerticeCoincidente()
    {
        var documento = new DocumentoCAD("Secondo vertice coincidente");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseDown(CreaPosizione(0, 0));

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal("I vertici del triangolo devono essere distinti.", status[^1]);
        Assert.Equal(
            new[] { new CoordinateMondo(0, 0) },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(4, 0));

        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal("Triangolo: seleziona il terzo vertice.", status[^1]);

        tool.OnMouseDown(CreaPosizione(0, 3));

        AsserisciTriangoloCreato(
            documento,
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(0, 3));
        Assert.Equal(3, anteprime);
        Assert.Equal("Triangolo creato.", status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaTerzoNonValido(CoordinateMondo candidato)
    {
        var documento = new DocumentoCAD("Terzo vertice non valido");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseDown(CreaPosizione(4, 0));
        Assert.Equal(2, anteprime);

        tool.OnMouseDown(new PosizionePuntatore(new Point(0, 0), candidato));

        Assert.Empty(documento.Entita);
        Assert.Equal(3, anteprime);
        Assert.Equal(MessaggioTerzoNonValido, status[^1]);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                candidato
            },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(0, 3));

        AsserisciTriangoloCreato(
            documento,
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(0, 3));
        Assert.Equal(4, anteprime);
        Assert.Equal("Triangolo creato.", status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaCoordinateNonFiniteSulPrimoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite primo vertice");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        EseguiClickNonFiniti(tool);

        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Equal(CoordinateNonFinite.Length, status.Count);
        Assert.All(status, messaggio => Assert.Equal(MessaggioCoordinateNonValide, messaggio));

        tool.OnMouseDown(CreaPosizione(1, 2));
        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(
            "Triangolo: seleziona il secondo vertice. Premi Esc per annullare.",
            status[^1]);
    }

    private static void VerificaCoordinateNonFiniteSulSecondoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite secondo vertice");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        var statusIniziali = status.Count;
        EseguiClickNonFiniti(tool);

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(CoordinateNonFinite.Length, status.Count - statusIniziali);
        Assert.All(status.Skip(statusIniziali), messaggio =>
            Assert.Equal(MessaggioCoordinateNonValide, messaggio));
        Assert.Equal(
            new[] { new CoordinateMondo(0, 0) },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(4, 0));
        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal("Triangolo: seleziona il terzo vertice.", status[^1]);
    }

    private static void VerificaCoordinateNonFiniteSulTerzoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite terzo vertice");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseDown(CreaPosizione(4, 0));
        var statusIniziali = status.Count;
        EseguiClickNonFiniti(tool);

        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal(CoordinateNonFinite.Length, status.Count - statusIniziali);
        Assert.All(status.Skip(statusIniziali), messaggio =>
            Assert.Equal(MessaggioCoordinateNonValide, messaggio));

        tool.OnMouseDown(CreaPosizione(0, 3));

        AsserisciTriangoloCreato(
            documento,
            new Coordinate2D(0, 0),
            new Coordinate2D(4, 0),
            new Coordinate2D(0, 3));
        Assert.Equal(3, anteprime);
        Assert.Equal("Triangolo creato.", status[^1]);
    }

    private static void VerificaAnnullamentoDopoPrimoClick()
    {
        var documento = new DocumentoCAD("Annullamento triangolo primo vertice");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.Cancel();
        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Empty(status);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 2));
        Assert.Equal(1, anteprime);
        Assert.Single(RilevaCoordinatePreview(tool));

        tool.Cancel();
        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal("Disegno del triangolo annullato.", status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(3, 4));
        Assert.Empty(documento.Entita);
        Assert.Equal(3, anteprime);
        Assert.Equal(
            "Triangolo: seleziona il secondo vertice. Premi Esc per annullare.",
            status[^1]);
    }

    private static void VerificaAnnullamentoDopoSecondoClick()
    {
        var documento = new DocumentoCAD("Annullamento triangolo secondo vertice");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseDown(CreaPosizione(4, 0));
        Assert.Equal(2, anteprime);
        Assert.Equal(3, RilevaCoordinatePreview(tool).Count);

        tool.Cancel();
        Assert.Empty(documento.Entita);
        Assert.Equal(3, anteprime);
        Assert.Equal("Disegno del triangolo annullato.", status[^1]);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 1));
        Assert.Empty(documento.Entita);
        Assert.Equal(4, anteprime);
        Assert.Equal(
            "Triangolo: seleziona il secondo vertice. Premi Esc per annullare.",
            status[^1]);
    }

    private static void VerificaFallimentoController()
    {
        var fake = new FakeController { EsitoCreaTriangolo = false };
        var tool = new TriangleTool(fake);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        tool.OnMouseDown(CreaPosizione(4, 0));
        Assert.Equal(2, anteprime);
        Assert.Equal(0, fake.ChiamateCreaTriangolo);

        tool.OnMouseDown(CreaPosizione(0, 3));

        Assert.Equal(1, fake.ChiamateCreaTriangolo);
        Assert.Equal(
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(4, 0),
                new Coordinate2D(0, 3)
            },
            fake.UltimiVertici);
        Assert.Equal("Creazione triangolo non riuscita.", status[^1]);
        Assert.DoesNotContain("Triangolo creato.", status);
        Assert.Equal(2, anteprime);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                new CoordinateMondo(0, 3)
            },
            RilevaCoordinatePreview(tool));

        fake.EsitoCreaTriangolo = true;
        tool.OnMouseDown(CreaPosizione(0, 3));

        Assert.Equal(2, fake.ChiamateCreaTriangolo);
        Assert.Equal(
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(4, 0),
                new Coordinate2D(0, 3)
            },
            fake.UltimiVertici);
        Assert.Equal("Triangolo creato.", status[^1]);
        Assert.Equal(3, anteprime);
        Assert.Empty(RilevaCoordinatePreview(tool));
    }

    private static void VerificaEventiAnteprima()
    {
        var documento = new DocumentoCAD("Anteprima triangolo");
        var controller = new EditorController(documento);
        var tool = new TriangleTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseMove(CreaPosizione(9, 9));
        Assert.Equal(0, anteprime);
        Assert.Empty(RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(0, 0));
        Assert.Equal(1, anteprime);
        Assert.Equal(
            new[] { new CoordinateMondo(0, 0) },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(4, 0));
        Assert.Equal(2, anteprime);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                new CoordinateMondo(4, 0)
            },
            RilevaCoordinatePreview(tool));

        tool.OnMouseMove(CreaPosizione(4, 3));
        Assert.Equal(3, anteprime);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                new CoordinateMondo(4, 3)
            },
            RilevaCoordinatePreview(tool));

        foreach (var (x, y) in CoordinateNonFinite)
        {
            tool.OnMouseMove(CreaPosizione(x, y));
        }

        Assert.Equal(3, anteprime);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                new CoordinateMondo(4, 3)
            },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(2, 0));
        Assert.Equal(4, anteprime);
        Assert.Empty(documento.Entita);
        Assert.Equal(MessaggioTerzoNonValido, status[^1]);
        Assert.Equal(
            new[]
            {
                new CoordinateMondo(0, 0),
                new CoordinateMondo(4, 0),
                new CoordinateMondo(2, 0)
            },
            RilevaCoordinatePreview(tool));

        tool.OnMouseDown(CreaPosizione(0, 3));
        Assert.Equal(5, anteprime);
        Assert.Equal("Triangolo creato.", status[^1]);
        Assert.Single(documento.Entita);
        Assert.Empty(RilevaCoordinatePreview(tool));

        var toolAnnullamento = new TriangleTool(controller);
        var statusAnnullamento = new List<string>();
        var anteprimeAnnullamento = 0;
        toolAnnullamento.StatusChanged += statusAnnullamento.Add;
        toolAnnullamento.PreviewChanged += () => anteprimeAnnullamento++;
        toolAnnullamento.OnMouseDown(CreaPosizione(-1, -1));
        Assert.Equal(1, anteprimeAnnullamento);
        Assert.Single(RilevaCoordinatePreview(toolAnnullamento));

        toolAnnullamento.Cancel();
        Assert.Equal(2, anteprimeAnnullamento);
        Assert.Equal("Disegno del triangolo annullato.", statusAnnullamento[^1]);
        Assert.Empty(RilevaCoordinatePreview(toolAnnullamento));
    }

    private static void VerificaArchitettura()
    {
        var tipo = typeof(TriangleTool);
        Assert.DoesNotContain(typeof(IEntityCreatingTool), tipo.GetInterfaces());
        Assert.Null(tipo.GetEvent("EntityCreated"));
        Assert.Null(tipo.GetMethod(
            "CreaVertice",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));

        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametro = Assert.Single(costruttore.GetParameters());
        Assert.Equal(typeof(IEditorController), parametro.ParameterType);
        Assert.Throws<ArgumentNullException>(() => new TriangleTool(null!));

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

    private static void EseguiClickNonFiniti(TriangleTool tool)
    {
        foreach (var (x, y) in CoordinateNonFinite)
        {
            tool.OnMouseDown(CreaPosizione(x, y));
        }
    }

    private static void AsserisciTriangoloCreato(
        DocumentoCAD documento,
        params Coordinate2D[] verticiAttesi)
    {
        var triangolo = Assert.IsType<Triangolo>(Assert.Single(documento.Entita));
        Assert.Equal(
            verticiAttesi,
            triangolo.Vertici.Select(vertice => new Coordinate2D(vertice.X, vertice.Y)));
    }

    private static PosizionePuntatore CreaPosizione(double x, double y)
    {
        return new PosizionePuntatore(new Point(0, 0), new CoordinateMondo(x, y));
    }

    private static List<CoordinateMondo> RilevaCoordinatePreview(TriangleTool tool)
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

    private static nint CreaCoordinateMouseLParam(int x, int y)
    {
        return (nint)((y << 16) | (x & 0xFFFF));
    }

    private static void EseguiSuSta(Action azione)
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

        public bool EsitoCreaTriangolo { get; set; }

        public int ChiamateCreaTriangolo { get; private set; }

        public Coordinate2D[]? UltimiVertici { get; private set; }

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici)
        {
            ChiamateCreaTriangolo++;
            UltimiVertici = vertici.ToArray();
            return EsitoCreaTriangolo;
        }

        public EditorSnapshot GetSnapshot() => throw new NotSupportedException();

        public bool CreaPunto(Coordinate2D posizione) => throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) => throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) => throw new NotSupportedException();

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) => throw new NotSupportedException();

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
