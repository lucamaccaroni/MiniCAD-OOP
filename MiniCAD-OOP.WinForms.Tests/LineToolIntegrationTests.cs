using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class LineToolIntegrationTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private static readonly nint MkLeftButton = (nint)0x0001;

    [Fact]
    public void CanvasConLineTool_CreaLineaCompletaTramiteController()
    {
        EseguiSuSta(VerificaCreazioneLineaAttraversoCanvas);
    }

    [Fact]
    public void LineTool_ConSecondoEstremoEntroLaSoglia_MantienePrimoEstremoEConsenteRiprova()
    {
        EseguiSuSta(VerificaSogliaMinima);
    }

    [Fact]
    public void LineTool_ConCoordinateNonFiniteAlPrimoClick_NonAcquisisceEstremo()
    {
        EseguiSuSta(VerificaCoordinateNonFiniteAlPrimoClick);
    }

    [Fact]
    public void LineTool_ConCoordinateNonFiniteAlSecondoClick_NonCreaEntita()
    {
        EseguiSuSta(VerificaCoordinateNonFiniteAlSecondoClick);
    }

    [Fact]
    public void LineTool_CancelAzzeraPreviewEStatus()
    {
        EseguiSuSta(VerificaAnnullamento);
    }

    [Fact]
    public void LineTool_RispettaContrattoArchitetturaleSenzaModel()
    {
        EseguiSuSta(VerificaArchitettura);
    }

    [Fact]
    public void LineTool_PreviewChanged_GestisceCicloDiVitaAnteprima()
    {
        EseguiSuSta(VerificaEventiAnteprima);
    }

    private static void VerificaCreazioneLineaAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione linea");
        var controller = new EditorController(documento);
        using var canvas = new CanvasControl(controller)
        {
            ClientSize = new Size(320, 320)
        };
        var tool = new LineTool(controller);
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
            "Linea: seleziona il secondo estremo. Premi Esc per annullare.",
            status[^1]);

        InviaMouseDown(handle, canvas, 6, 8);

        var linea = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Equal(2, linea.Id);
        Assert.Equal("Linea 2", linea.Nome);
        Assert.Equal(Colore.Blu, linea.Colore);
        Assert.Same(controller.LayerCorrente, linea.Layer);
        Assert.Equal("Principale", linea.Layer.Nome);

        Assert.Equal((0, "Estremo linea 0"), (linea.Inizio.Id, linea.Inizio.Nome));
        Assert.Equal((1, "Estremo linea 1"), (linea.Fine.Id, linea.Fine.Nome));
        Assert.Equal(
            new Coordinate2D(2, 3),
            new Coordinate2D(linea.Inizio.X, linea.Inizio.Y));
        Assert.Equal(
            new Coordinate2D(6, 8),
            new Coordinate2D(linea.Fine.X, linea.Fine.Y));
        Assert.All(new[] { linea.Inizio, linea.Fine }, estremo =>
        {
            Assert.Equal(Colore.Blu, estremo.Colore);
            Assert.Same(controller.LayerCorrente, estremo.Layer);
        });

        Assert.Equal(2, anteprime);
        Assert.Equal("Linea creata.", status[^1]);
        Assert.Equal(0, DisegnaPreview(tool));

        var dato = Assert.Single(controller.GetSnapshot().EntitaVisibili);
        Assert.Equal((2, "Linea 2", "Linea"), (dato.Id, dato.Nome, dato.Tipo));
        Assert.Equal(
            new[] { new Coordinate2D(2, 3), new Coordinate2D(6, 8) },
            dato.Vertici);
    }

    private static void VerificaSogliaMinima()
    {
        var documento = new DocumentoCAD("Soglia minima");
        var controller = new EditorController(documento);
        var tool = new LineTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(0, 0));
        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);

        tool.OnMouseDown(CreaPosizione(0.05, 0));
        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.StartsWith("Estremi troppo vicini", status[^1]);
        Assert.Equal(2, DisegnaPreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 0));

        var linea = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Equal(
            new Coordinate2D(0, 0),
            new Coordinate2D(linea.Inizio.X, linea.Inizio.Y));
        Assert.Equal(
            new Coordinate2D(1, 0),
            new Coordinate2D(linea.Fine.X, linea.Fine.Y));
        Assert.Equal(2, anteprime);
        Assert.Equal("Linea creata.", status[^1]);
        Assert.Equal(0, DisegnaPreview(tool));
    }

    private static void VerificaCoordinateNonFiniteAlPrimoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite primo estremo");
        var controller = new EditorController(documento);
        var tool = new LineTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        var nonFinite = new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        foreach (var valore in nonFinite)
        {
            tool.OnMouseDown(CreaPosizione(valore, 0));
            tool.OnMouseDown(CreaPosizione(0, valore));
        }

        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Equal(6, status.Count);
        Assert.All(status, messaggio => Assert.Equal(
            "Coordinate non valide: X e Y devono essere valori finiti.",
            messaggio));

        tool.OnMouseDown(CreaPosizione(1, 2));
        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(
            "Linea: seleziona il secondo estremo. Premi Esc per annullare.",
            status[^1]);
    }

    private static void VerificaCoordinateNonFiniteAlSecondoClick()
    {
        var documento = new DocumentoCAD("Coordinate non finite secondo estremo");
        var controller = new EditorController(documento);
        var tool = new LineTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizione(1, 2));
        var statusIniziali = status.Count;

        var nonFinite = new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        foreach (var valore in nonFinite)
        {
            tool.OnMouseDown(CreaPosizione(valore, 0));
            tool.OnMouseDown(CreaPosizione(0, valore));
        }

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprime);
        Assert.Equal(2, DisegnaPreview(tool));
        Assert.Equal(6, status.Count - statusIniziali);
        Assert.All(status.Skip(statusIniziali), messaggio => Assert.Equal(
            "Coordinate non valide: X e Y devono essere valori finiti.",
            messaggio));

        tool.OnMouseDown(CreaPosizione(3, 4));

        var linea = Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Equal(
            new Coordinate2D(1, 2),
            new Coordinate2D(linea.Inizio.X, linea.Inizio.Y));
        Assert.Equal(
            new Coordinate2D(3, 4),
            new Coordinate2D(linea.Fine.X, linea.Fine.Y));
        Assert.Equal(2, anteprime);
    }

    private static void VerificaAnnullamento()
    {
        var documento = new DocumentoCAD("Annullamento linea");
        var controller = new EditorController(documento);
        var tool = new LineTool(controller);
        var status = new List<string>();
        var anteprime = 0;
        tool.StatusChanged += status.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.Cancel();
        Assert.Empty(documento.Entita);
        Assert.Equal(0, anteprime);
        Assert.Empty(status);
        Assert.Equal(0, DisegnaPreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 2));
        Assert.Equal(1, anteprime);
        Assert.Equal(2, DisegnaPreview(tool));

        tool.Cancel();
        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprime);
        Assert.Equal("Disegno della linea annullato.", status[^1]);
        Assert.Equal(0, DisegnaPreview(tool));

        tool.OnMouseMove(CreaPosizione(3, 4));
        Assert.Equal(2, anteprime);

        tool.OnMouseDown(CreaPosizione(5, 6));
        Assert.Empty(documento.Entita);
        Assert.Equal(3, anteprime);
    }

    private static void VerificaArchitettura()
    {
        var tipo = typeof(LineTool);
        Assert.DoesNotContain(typeof(IEntityCreatingTool), tipo.GetInterfaces());
        Assert.Null(tipo.GetEvent("EntityCreated"));

        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametro = Assert.Single(costruttore.GetParameters());
        Assert.Equal(typeof(IEditorController), parametro.ParameterType);
        Assert.Throws<ArgumentNullException>(() => new LineTool(null!));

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

    private static void VerificaEventiAnteprima()
    {
        var documento = new DocumentoCAD("Anteprima linea");
        var controller = new EditorController(documento);
        var tool = new LineTool(controller);
        var anteprime = 0;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseMove(CreaPosizione(4, 5));
        Assert.Equal(0, anteprime);
        Assert.Equal(0, DisegnaPreview(tool));

        tool.OnMouseDown(CreaPosizione(1, 2));
        Assert.Equal(1, anteprime);
        Assert.Equal(2, DisegnaPreview(tool));

        tool.OnMouseMove(CreaPosizione(3, 4));
        Assert.Equal(2, anteprime);
        Assert.Equal(2, DisegnaPreview(tool));

        tool.OnMouseMove(CreaPosizione(double.NaN, 0));
        tool.OnMouseMove(CreaPosizione(0, double.PositiveInfinity));
        tool.OnMouseMove(CreaPosizione(double.NegativeInfinity, 0));
        Assert.Equal(2, anteprime);

        tool.OnMouseDown(CreaPosizione(6, 8));
        Assert.Equal(3, anteprime);
        Assert.IsType<Linea>(Assert.Single(documento.Entita));
        Assert.Equal(0, DisegnaPreview(tool));

        var toolAnnullamento = new LineTool(controller);
        var statusAnnullamento = new List<string>();
        var anteprimeAnnullamento = 0;
        toolAnnullamento.StatusChanged += statusAnnullamento.Add;
        toolAnnullamento.PreviewChanged += () => anteprimeAnnullamento++;
        toolAnnullamento.OnMouseDown(CreaPosizione(-1, -1));
        Assert.Equal(1, anteprimeAnnullamento);
        Assert.Equal(2, DisegnaPreview(toolAnnullamento));

        toolAnnullamento.Cancel();
        Assert.Equal(2, anteprimeAnnullamento);
        Assert.Equal("Disegno della linea annullato.", statusAnnullamento[^1]);
        Assert.Equal(0, DisegnaPreview(toolAnnullamento));
    }

    private static PosizionePuntatore CreaPosizione(double x, double y)
    {
        return new PosizionePuntatore(new Point(0, 0), new CoordinateMondo(x, y));
    }

    private static int DisegnaPreview(LineTool tool)
    {
        using var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        var conversioni = 0;
        tool.DrawPreview(graphics, _ =>
        {
            conversioni++;
            return new PointF(5, 5);
        });

        return conversioni;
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
}
