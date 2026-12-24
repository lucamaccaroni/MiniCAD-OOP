using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class SelectionMoveIntegrationTests
{
    private const uint WmMouseMove = 0x0200;
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;
    private static readonly nint MkLeftButton = (nint)0x0001;

    [Fact]
    public void Canvas_SelezionaESpostaEntitaSenzaDuplicarla()
    {
        Exception? errore = null;
        var thread = new Thread(() =>
        {
            try
            {
                VerificaSelezioneESpostamento();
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

    private static void VerificaSelezioneESpostamento()
    {
        var documento = new DocumentoCAD("Selezione e spostamento");
        var layer = new Layer("Principale");
        var puntoIniziale = new Punto(42, "Punto di prova", Colore.Verde, layer, 2, 3);
        documento.AggiungiEntita(puntoIniziale);

        using var canvas = new CanvasControl(documento)
        {
            ClientSize = new Size(320, 320)
        };
        var selectionTool = new SelectionTool(
            documento,
            coordinate => canvas.WorldToScreen(coordinate.X, coordinate.Y));
        canvas.UsaStrumento(selectionTool);
        var handle = canvas.Handle;

        InviaMouseDown(handle, canvas, 2, 3);

        Assert.True(canvas.HaSelezione);
        Assert.Same(puntoIniziale, canvas.EntitaSelezionata);
        Assert.Single(documento.Entita);
        Assert.Equal(2, puntoIniziale.X);
        Assert.Equal(3, puntoIniziale.Y);

        var moveTool = new MoveTool(Assert.IsType<Punto>(canvas.EntitaSelezionata));
        canvas.UsaStrumento(moveTool);

        InviaMouseDown(handle, canvas, 2, 3);
        InviaMouseMove(handle, canvas, 5, 1);
        InviaMouseUp(handle, canvas, 5, 1);

        var puntoSpostato = Assert.IsType<Punto>(Assert.Single(documento.Entita));
        Assert.NotSame(puntoIniziale, puntoSpostato);
        Assert.Equal(42, puntoSpostato.Id);
        Assert.Equal(5, puntoSpostato.X);
        Assert.Equal(1, puntoSpostato.Y);
        Assert.Equal("Punto di prova", puntoSpostato.Nome);
        Assert.Equal(Colore.Verde, puntoSpostato.Colore);
        Assert.Same(layer, puntoSpostato.Layer);
        Assert.Same(puntoSpostato, canvas.EntitaSelezionata);
        Assert.True(canvas.HaSelezione);
        Assert.Equal(2, puntoIniziale.X);
        Assert.Equal(3, puntoIniziale.Y);
    }

    private static void InviaMouseDown(
        nint handle,
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        SendMessage(
            handle,
            WmLeftButtonDown,
            MkLeftButton,
            CreaCoordinateMouseLParam(canvas, mondoX, mondoY));
    }

    private static void InviaMouseMove(
        nint handle,
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        SendMessage(
            handle,
            WmMouseMove,
            MkLeftButton,
            CreaCoordinateMouseLParam(canvas, mondoX, mondoY));
    }

    private static void InviaMouseUp(
        nint handle,
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        SendMessage(
            handle,
            WmLeftButtonUp,
            0,
            CreaCoordinateMouseLParam(canvas, mondoX, mondoY));
    }

    private static nint CreaCoordinateMouseLParam(
        CanvasControl canvas,
        double mondoX,
        double mondoY)
    {
        var posizione = canvas.WorldToScreen(mondoX, mondoY);
        var x = (int)Math.Round(posizione.X);
        var y = (int)Math.Round(posizione.Y);
        return (nint)((y << 16) | (x & 0xFFFF));
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    private static extern nint SendMessage(
        nint hWnd,
        uint message,
        nint wParam,
        nint lParam);
}
