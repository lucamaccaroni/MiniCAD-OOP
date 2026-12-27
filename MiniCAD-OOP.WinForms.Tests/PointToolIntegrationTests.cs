using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class PointToolIntegrationTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private static readonly nint MkLeftButton = (nint)0x0001;

    [Fact]
    public void CanvasConPointTool_AlClickAggiungePuntoAlDocumento()
    {
        EseguiSuSta(VerificaCreazionePuntoAttraversoCanvas);
    }

    [Fact]
    public void PointTool_ConCoordinateNonFiniteNonCreaEntita()
    {
        EseguiSuSta(VerificaCoordinateNonFinite);
    }

    private static void VerificaCreazionePuntoAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione");
        var controller = new EditorController(documento);
        using var canvas = new CanvasControl(controller)
        {
            ClientSize = new Size(320, 320)
        };
        var tool = new PointTool(controller);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        Assert.Empty(documento.Entita);
        canvas.UsaStrumento(tool);

        var handle = canvas.Handle;
        SendMessage(
            handle,
            WmLeftButtonDown,
            MkLeftButton,
            CreaCoordinateMouseLParam(180, 130));

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal(0, punto.Id);
        Assert.Equal("Punto 0", punto.Nome);
        Assert.Equal(Colore.Blu, punto.Colore);
        Assert.Same(controller.LayerCorrente, punto.Layer);
        Assert.Equal("Principale", punto.Layer.Nome);
        Assert.Equal(2, punto.X);
        Assert.Equal(3, punto.Y);
        Assert.Contains("Punto creato.", status);
        Assert.DoesNotContain(typeof(IEntityCreatingTool), typeof(PointTool).GetInterfaces());
    }

    private static void VerificaCoordinateNonFinite()
    {
        var documento = new DocumentoCAD("Coordinate non finite");
        var controller = new EditorController(documento);
        var tool = new PointTool(controller);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        foreach (var coordinata in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            tool.OnMouseDown(new PosizionePuntatore(
                new Point(0, 0),
                new CoordinateMondo(coordinata, 0)));
        }

        Assert.Empty(documento.Entita);
        Assert.Equal(3, status.Count);
        Assert.All(status, messaggio => Assert.Equal("Creazione punto non riuscita.", messaggio));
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

    private static nint CreaCoordinateMouseLParam(int x, int y)
    {
        return (nint)((y << 16) | (x & 0xFFFF));
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    private static extern nint SendMessage(
        nint hWnd,
        uint message,
        nint wParam,
        nint lParam);
}
