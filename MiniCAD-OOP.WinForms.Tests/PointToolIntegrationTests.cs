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
        Exception? errore = null;
        var thread = new Thread(() =>
        {
            try
            {
                VerificaCreazionePuntoAttraversoCanvas();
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

    private static void VerificaCreazionePuntoAttraversoCanvas()
    {
        var documento = new DocumentoCAD("Test integrazione");
        var layer = new Layer("Principale");
        var context = new DrawingToolContext(() => 42, layer, Colore.Verde);
        using var canvas = new CanvasControl(documento)
        {
            ClientSize = new Size(320, 320)
        };
        var tool = new PointTool(context);

        Assert.Empty(documento.Entita);
        canvas.UsaStrumento(tool);

        var handle = canvas.Handle;
        SendMessage(
            handle,
            WmLeftButtonDown,
            MkLeftButton,
            CreaCoordinateMouseLParam(180, 130));

        var punto = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.Equal(42, punto.Id);
        Assert.Equal("Punto 42", punto.Nome);
        Assert.Equal(Colore.Verde, punto.Colore);
        Assert.Same(layer, punto.Layer);
        Assert.Equal(2, punto.X);
        Assert.Equal(3, punto.Y);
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
