using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class RectangleToolIntegrationTests
{
    private const uint WmMouseMove = 0x0200;
    private const uint WmLeftButtonDown = 0x0201;
    private static readonly nint MkLeftButton = (nint)0x0001;

    [Fact]
    public void CanvasConRectangleTool_CreaRettangoloAlSecondoClick()
    {
        EseguiSuThreadSta(VerificaCreazioneRettangoloAttraversoCanvas);
    }

    [Fact]
    public void CanvasConRectangleTool_RifiutaDimensioniNulleEMantienePossibilitaDiRiprova()
    {
        EseguiSuThreadSta(VerificaRifiutoInputERiprova);
    }

    [Fact]
    public void Canvas_CambiandoStrumentoAnnullaRettangoloIncompletoEAttivaIlPunto()
    {
        EseguiSuThreadSta(VerificaCambioStrumentoDuranteDisegno);
    }

    [Fact]
    public void Canvas_AnnullaOperazioneReimpostaRettangoloEConsenteUnNuovoDisegno()
    {
        EseguiSuThreadSta(VerificaAnnullamentoERipresaDisegno);
    }

    private static void VerificaCreazioneRettangoloAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione");
        var layer = new Layer("Principale");
        var prossimoId = 100;
        var context = new DrawingToolContext(() => prossimoId++, layer, Colore.Ciano);
        using var canvas = CreaCanvas(documento);
        var tool = new RectangleTool(context);
        var anteprimeNotificate = 0;
        tool.PreviewChanged += () => anteprimeNotificate++;

        Assert.Empty(documento.Entita);
        canvas.UsaStrumento(tool);
        var handle = canvas.Handle;

        InviaMouseDown(handle, 2, 3);

        Assert.Empty(documento.Entita);
        Assert.Equal(1, anteprimeNotificate);

        InviaMouseMove(handle, 6, 8);

        Assert.Empty(documento.Entita);
        Assert.Equal(2, anteprimeNotificate);

        InviaMouseDown(handle, 6, 8);

        var rettangolo = Assert.IsType<Rettangolo>(Assert.Single(documento.Entita));
        Assert.Equal(104, rettangolo.Id);
        Assert.Equal("Rettangolo 104", rettangolo.Nome);
        Assert.Equal(Colore.Ciano, rettangolo.Colore);
        Assert.Same(layer, rettangolo.Layer);
        Assert.Equal(
            new[] { (2d, 3d), (6d, 3d), (6d, 8d), (2d, 8d) },
            rettangolo.Vertici.Select(punto => (punto.X, punto.Y)));
        Assert.Equal(20, rettangolo.Area());
        Assert.Equal(18, rettangolo.Perimetro());
        Assert.Equal(3, anteprimeNotificate);
    }

    private static void VerificaRifiutoInputERiprova()
    {
        var documento = new DocumentoCAD("Test input non valido");
        var layer = new Layer("Principale");
        var prossimoId = 200;
        var context = new DrawingToolContext(() => prossimoId++, layer, Colore.Verde);
        using var canvas = CreaCanvas(documento);
        var tool = new RectangleTool(context);
        string? ultimoStatus = null;
        canvas.StatusChanged += messaggio => ultimoStatus = messaggio;

        canvas.UsaStrumento(tool);
        var handle = canvas.Handle;
        InviaMouseDown(handle, 2, 3);
        InviaMouseDown(handle, 2, 3);

        Assert.Empty(documento.Entita);
        Assert.Equal(200, prossimoId);
        Assert.StartsWith("Larghezza e altezza devono essere almeno ", ultimoStatus);
        Assert.EndsWith("unità mondo.", ultimoStatus);

        InviaMouseDown(handle, 6, 8);

        var rettangolo = Assert.IsType<Rettangolo>(Assert.Single(documento.Entita));
        Assert.Equal(204, rettangolo.Id);
        Assert.Equal(205, prossimoId);
        Assert.Equal(Colore.Verde, rettangolo.Colore);
        Assert.Same(layer, rettangolo.Layer);
        Assert.Equal(20, rettangolo.Area());
        Assert.Equal(18, rettangolo.Perimetro());
    }

    private static void VerificaCambioStrumentoDuranteDisegno()
    {
        var documento = new DocumentoCAD("Cambio strumento");
        var layerRettangolo = new Layer("Rettangoli");
        var layerPunto = new Layer("Punti");
        var prossimoIdRettangolo = 300;
        var prossimoIdPunto = 500;
        using var canvas = CreaCanvas(documento);
        var rectangleTool = new RectangleTool(
            new DrawingToolContext(() => prossimoIdRettangolo++, layerRettangolo));
        var pointTool = new PointTool(
            new DrawingToolContext(() => prossimoIdPunto++, layerPunto, Colore.Magenta));
        var status = new List<string>();
        canvas.StatusChanged += status.Add;

        canvas.UsaStrumento(rectangleTool);
        var handle = canvas.Handle;
        InviaMouseDown(handle, 2, 3);

        Assert.Empty(documento.Entita);

        canvas.UsaStrumento(pointTool);

        Assert.Empty(documento.Entita);
        Assert.Contains("Strumento attivo.", status);

        InviaMouseDown(handle, 6, 8);

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal(500, punto.Id);
        Assert.Equal("Punto 500", punto.Nome);
        Assert.Equal(Colore.Magenta, punto.Colore);
        Assert.Same(layerPunto, punto.Layer);
        Assert.Equal(6, punto.X);
        Assert.Equal(8, punto.Y);
        Assert.Equal(300, prossimoIdRettangolo);
        Assert.Equal(501, prossimoIdPunto);
    }

    private static void VerificaAnnullamentoERipresaDisegno()
    {
        var documento = new DocumentoCAD("Annullamento disegno");
        var layer = new Layer("Rettangoli");
        var prossimoId = 700;
        using var canvas = CreaCanvas(documento);
        var rectangleTool = new RectangleTool(
            new DrawingToolContext(() => prossimoId++, layer, Colore.Ciano));
        var status = new List<string>();
        canvas.StatusChanged += status.Add;

        canvas.UsaStrumento(rectangleTool);
        var handle = canvas.Handle;
        InviaMouseDown(handle, 2, 3);

        Assert.Empty(documento.Entita);

        canvas.AnnullaOperazione();

        Assert.Empty(documento.Entita);
        Assert.Contains("Disegno del rettangolo annullato.", status);
        Assert.Equal(700, prossimoId);

        InviaMouseDown(handle, 2, 3);
        InviaMouseDown(handle, 6, 8);

        var rettangolo = Assert.IsType<Rettangolo>(Assert.Single(documento.Entita));
        Assert.Equal(704, rettangolo.Id);
        Assert.Equal(20, rettangolo.Area());
        Assert.Equal(18, rettangolo.Perimetro());
        Assert.Same(layer, rettangolo.Layer);
        Assert.Equal(705, prossimoId);
    }

    private static CanvasControl CreaCanvas(DocumentoCAD documento)
    {
        return new CanvasControl(documento)
        {
            ClientSize = new Size(320, 320)
        };
    }

    private static void InviaMouseDown(nint handle, double mondoX, double mondoY)
    {
        var (x, y) = MondoASchermo(mondoX, mondoY);
        SendMessage(
            handle,
            WmLeftButtonDown,
            MkLeftButton,
            CreaCoordinateMouseLParam(x, y));
    }

    private static void InviaMouseMove(nint handle, double mondoX, double mondoY)
    {
        var (x, y) = MondoASchermo(mondoX, mondoY);
        SendMessage(handle, WmMouseMove, 0, CreaCoordinateMouseLParam(x, y));
    }

    private static (int X, int Y) MondoASchermo(double x, double y)
    {
        const int dimensioneCanvas = 320;
        const double scala = 10;

        return (
            (int)(dimensioneCanvas / 2 + x * scala),
            (int)(dimensioneCanvas / 2 - y * scala));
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
}
