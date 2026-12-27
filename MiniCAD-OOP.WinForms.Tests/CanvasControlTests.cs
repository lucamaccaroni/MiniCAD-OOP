using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;
using DrawingColor = System.Drawing.Color;

namespace MiniCAD_OOP.WinForms.Tests;

public class CanvasControlTests
{
    private const uint WmMouseMove = 0x0200;
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;
    private const int DimensioneCanvas = 320;
    private const int ColoreRosso = unchecked((int)0xFFD62728);
    private const int ColoreVerde = unchecked((int)0xFF2CA02C);
    private const int ColoreArancione = unchecked((int)0xFFE45A12);
    private static readonly nint MkLeftButton = (nint)0x0001;

    [Fact]
    public void Canvas_RenderingPunto()
    {
        VerificaRenderingEntita(
            "Punto",
            new[] { new Coordinate2D(-2, 3) },
            new Coordinate2D(-2, 3));
    }

    [Fact]
    public void Canvas_RenderingLinea()
    {
        VerificaRenderingEntita(
            "Linea",
            new[]
            {
                new Coordinate2D(-3, 2),
                new Coordinate2D(3, 2)
            },
            new Coordinate2D(0, 2));
    }

    [Fact]
    public void Canvas_RenderingTriangolo()
    {
        VerificaRenderingEntita(
            "Triangolo",
            new[]
            {
                new Coordinate2D(-3, -2),
                new Coordinate2D(3, -2),
                new Coordinate2D(0, 3)
            },
            new Coordinate2D(0, -2));
    }

    [Fact]
    public void Canvas_RenderingRettangolo()
    {
        VerificaRenderingEntita(
            "Rettangolo",
            new[]
            {
                new Coordinate2D(-3, -2),
                new Coordinate2D(3, -2),
                new Coordinate2D(3, 2),
                new Coordinate2D(-3, 2)
            },
            new Coordinate2D(3, 0));
    }

    [Fact]
    public void Canvas_RenderingQuadrato()
    {
        VerificaRenderingEntita(
            "Quadrato",
            new[]
            {
                new Coordinate2D(-2, -2),
                new Coordinate2D(2, -2),
                new Coordinate2D(2, 2),
                new Coordinate2D(-2, 2)
            },
            new Coordinate2D(2, 0));
    }

    [Fact]
    public void Canvas_RenderingUsaColoreArgbEsatto()
    {
        EseguiSuSta(() =>
        {
            var coloreArgb = ColoreArancione;
            var entita = CreaEntita(
                1,
                "Punto",
                coloreArgb,
                new Coordinate2D(1, 1));
            var fake = new FakeCanvasController(CreaSnapshot(null, entita));
            using var canvas = CreaCanvas(fake);
            using var bitmap = Disegna(canvas);

            Assert.True(ColorePresente(
                bitmap,
                canvas.WorldToScreen(1, 1),
                5,
                DrawingColor.FromArgb(coloreArgb),
                3));
        });
    }

    [Fact]
    public void Canvas_SelezioneTramiteIdEspostaComeDtoEdEvidenziata()
    {
        EseguiSuSta(() =>
        {
            var rosso = CreaEntita(
                10,
                "Punto",
                ColoreRosso,
                new Coordinate2D(-3, -2));
            var verde = CreaEntita(
                20,
                "Punto",
                ColoreVerde,
                new Coordinate2D(3, 2));
            var fake = new FakeCanvasController(
                CreaSnapshot(20, rosso, verde));
            using var canvas = CreaCanvas(fake);

            Assert.True(canvas.HaSelezione);
            var selezionata = Assert.IsType<EntitaViewData>(
                canvas.EntitaSelezionata);
            Assert.Equal(20, selezionata.Id);
            Assert.Equal("Entità 20", selezionata.Nome);

            using (var bitmap = Disegna(canvas))
            {
                var centroVerde = canvas.WorldToScreen(3, 2);
                var centroRosso = canvas.WorldToScreen(-3, -2);
                Assert.True(ColorePresente(
                    bitmap,
                    new PointF(centroVerde.X + 7, centroVerde.Y),
                    3,
                    DrawingColor.DodgerBlue,
                    60));
                Assert.False(ColorePresente(
                    bitmap,
                    new PointF(centroRosso.X + 7, centroRosso.Y),
                    3,
                    DrawingColor.DodgerBlue,
                    60));
            }

            fake.CambiaSnapshot(CreaSnapshot(10, rosso, verde));
            Assert.Equal(10, canvas.EntitaSelezionata?.Id);

            fake.CambiaSnapshot(CreaSnapshot(null, rosso, verde));
            Assert.False(canvas.HaSelezione);
            Assert.Null(canvas.EntitaSelezionata);
        });
    }

    [Fact]
    public void Canvas_AggiornaRenderingDopoStatoCambiato()
    {
        EseguiSuSta(() =>
        {
            var fake = new FakeCanvasController(CreaSnapshot(null));
            using var canvas = CreaCanvas(fake);
            var stato = new List<string>();
            canvas.StatusChanged += stato.Add;

            using (var vuoto = Disegna(canvas))
            {
                Assert.False(ColorePresente(
                    vuoto,
                    canvas.WorldToScreen(0, 2),
                    8,
                    DrawingColor.FromArgb(ColoreRosso),
                    30));
            }

            var punto = CreaEntita(
                1,
                "Punto",
                ColoreRosso,
                new Coordinate2D(0, 2));
            fake.CambiaSnapshot(CreaSnapshot(1, punto));
            fake.EmettiMessaggio("Messaggio controller");

            Assert.Contains("Messaggio controller", stato);
            Assert.True(canvas.HaSelezione);
            Assert.Equal(1, canvas.EntitaSelezionata?.Id);

            using var aggiornato = Disegna(canvas);
            Assert.True(ColorePresente(
                aggiornato,
                canvas.WorldToScreen(0, 2),
                5,
                DrawingColor.FromArgb(ColoreRosso),
                30));
        });
    }

    [Fact]
    public void Canvas_GestisceSnapshotVuotoENullo()
    {
        EseguiSuSta(() =>
        {
            var fake = new FakeCanvasController(CreaSnapshot(null));
            using var canvas = CreaCanvas(fake);

            Assert.False(canvas.HaSelezione);
            Assert.Null(canvas.EntitaSelezionata);
            using (var bitmap = Disegna(canvas))
            {
                Assert.False(ColorePresente(
                    bitmap,
                    new PointF(DimensioneCanvas / 2f, DimensioneCanvas / 2f),
                    8,
                    DrawingColor.FromArgb(ColoreRosso),
                    30));
            }

            fake.CambiaSnapshot(null);
            using (var bitmap = Disegna(canvas))
            {
                Assert.False(canvas.HaSelezione);
                Assert.Null(canvas.EntitaSelezionata);
                Assert.Equal(DimensioneCanvas, bitmap.Width);
            }

            var fakeNullo = new FakeCanvasController(null);
            using var canvasNullo = CreaCanvas(fakeNullo);
            Assert.False(canvasNullo.HaSelezione);
            Assert.Null(canvasNullo.EntitaSelezionata);
            using var bitmapNullo = Disegna(canvasNullo);
            Assert.Equal(DimensioneCanvas, bitmapNullo.Width);
        });
    }

    [Fact]
    public void Canvas_LayerNascostoNonVieneDisegnato()
    {
        EseguiSuSta(() =>
        {
            var documento = new DocumentoCAD("Layer nascosto");
            var visibile = documento.CreaLayer("Visibile");
            var nascosto = documento.CreaLayer("Nascosto");
            var puntoVisibile = new Punto(
                1,
                "Visibile",
                Colore.Rosso,
                visibile,
                -3,
                0);
            var puntoNascosto = new Punto(
                2,
                "Nascosto",
                Colore.Blu,
                nascosto,
                3,
                0);
            documento.AggiungiEntita(puntoVisibile);
            documento.AggiungiEntita(puntoNascosto);
            var controller = new EditorController(documento);
            using var canvas = CreaCanvas(controller);

            using (var iniziale = Disegna(canvas))
            {
                Assert.True(ColorePresente(
                    iniziale,
                    canvas.WorldToScreen(-3, 0),
                    5,
                    DrawingColor.FromArgb(unchecked((int)0xFFFF0000)),
                    40));
                Assert.True(ColorePresente(
                    iniziale,
                    canvas.WorldToScreen(3, 0),
                    5,
                    DrawingColor.FromArgb(unchecked((int)0xFF0000FF)),
                    40));
            }

            Assert.True(controller.SelezionaPerId(2));
            Assert.Equal(2, canvas.EntitaSelezionata?.Id);
            Assert.True(controller.ImpostaVisibilitaLayer("Nascosto", false));

            using var dopo = Disegna(canvas);
            Assert.True(ColorePresente(
                dopo,
                canvas.WorldToScreen(-3, 0),
                5,
                DrawingColor.FromArgb(unchecked((int)0xFFFF0000)),
                40));
            Assert.False(ColorePresente(
                dopo,
                canvas.WorldToScreen(3, 0),
                8,
                DrawingColor.FromArgb(unchecked((int)0xFF0000FF)),
                40));
            Assert.False(canvas.HaSelezione);
            Assert.Null(canvas.EntitaSelezionata);
        });
    }

    [Fact]
    public void Canvas_MoveToolPreview_EscludeOriginaleEConsenteRipristino()
    {
        EseguiSuSta(() =>
        {
            var documento = new DocumentoCAD("Preview spostamento");
            var layer = new Layer("Principale");
            var punto = new Punto(
                42,
                "Punto",
                Colore.Verde,
                layer,
                2,
                3);
            documento.AggiungiEntita(punto);
            var controller = new EditorController(documento);
            Assert.True(controller.SelezionaPerId(42));
            using var canvas = CreaCanvas(controller);
            var moveTool = new MoveTool(controller);
            canvas.UsaStrumento(moveTool);
            var handle = canvas.Handle;
            var verde = DrawingColor.FromArgb(unchecked((int)0xFF008000));

            InviaMouseDown(handle, canvas, 2, 3);
            InviaMouseMove(handle, canvas, 5, 6);

            var anteprima = Assert.IsType<EntitaViewData>(
                ((IPreviewDrawingTool)moveTool).EntitaAnteprima);
            Assert.Equal(42, anteprima.Id);
            Assert.Equal(
                new Coordinate2D(5, 6),
                Assert.Single(anteprima.Vertici));
            var snapshotDurante = controller.GetSnapshot();
            Assert.Equal(
                new Coordinate2D(2, 3),
                Assert.Single(Assert.Single(snapshotDurante.EntitaVisibili).Vertici));

            using (var durante = Disegna(canvas))
            {
                var originale = canvas.WorldToScreen(2, 3);
                var spostato = canvas.WorldToScreen(5, 6);
                Assert.False(ColorePresente(
                    durante,
                    originale,
                    9,
                    verde,
                    30));
                Assert.True(ColorePresente(
                    durante,
                    spostato,
                    5,
                    verde,
                    30));
                Assert.True(ColorePresente(
                    durante,
                    new PointF(spostato.X + 7, spostato.Y),
                    3,
                    DrawingColor.DodgerBlue,
                    60));
            }

            InviaMouseUp(handle, canvas, 5, 6);

            Assert.Null(moveTool.EntitaAnteprima);
            Assert.Null(((IPreviewDrawingTool)moveTool).EntitaAnteprima);
            Assert.Equal(
                new Coordinate2D(5, 6),
                Assert.Single(Assert.Single(
                    controller.GetSnapshot().EntitaVisibili).Vertici));

            using var dopo = Disegna(canvas);
            var originaleDopo = canvas.WorldToScreen(2, 3);
            var spostatoDopo = canvas.WorldToScreen(5, 6);
            Assert.False(ColorePresente(
                dopo,
                originaleDopo,
                9,
                verde,
                30));
            Assert.True(ColorePresente(
                dopo,
                spostatoDopo,
                5,
                verde,
                30));
            Assert.True(ColorePresente(
                dopo,
                new PointF(spostatoDopo.X + 7, spostatoDopo.Y),
                3,
                DrawingColor.DodgerBlue,
                60));
        });
    }

    [Fact]
    public void Canvas_PreviewNonCorrispondenteNonEscludeEntitaEsistenti()
    {
        EseguiSuSta(() =>
        {
            var esistente = CreaEntita(
                1,
                "Punto",
                ColoreVerde,
                new Coordinate2D(-3, -2));
            var fake = new FakeCanvasController(
                CreaSnapshot(1, esistente));
            using var canvas = CreaCanvas(fake);
            var tool = new StrumentoPreview
            {
                EntitaAnteprima = CreaEntita(
                    99,
                    "Punto",
                    ColoreArancione,
                    new Coordinate2D(3, 2))
            };
            canvas.UsaStrumento(tool);

            using var bitmap = Disegna(canvas);
            Assert.True(ColorePresente(
                bitmap,
                canvas.WorldToScreen(-3, -2),
                5,
                DrawingColor.FromArgb(ColoreVerde),
                30));
            Assert.True(ColorePresente(
                bitmap,
                canvas.WorldToScreen(3, 2),
                5,
                DrawingColor.FromArgb(ColoreArancione),
                30));

            var centroEsistente = canvas.WorldToScreen(-3, -2);
            Assert.True(ColorePresente(
                bitmap,
                new PointF(centroEsistente.X + 7, centroEsistente.Y),
                3,
                DrawingColor.DodgerBlue,
                60));
        });
    }

    [Fact]
    public void IPreviewDrawingTool_AnteprimaDtoHaDefaultNull()
    {
        var strumento = new StrumentoConSoloPreview();
        Assert.Null(((IPreviewDrawingTool)strumento).EntitaAnteprima);

        var moveTool = new MoveTool(new FakeCanvasController(CreaSnapshot(null)));
        Assert.Null(((IPreviewDrawingTool)moveTool).EntitaAnteprima);
    }

    [Fact]
    public void Canvas_PreviewChangedInvalidaIlControllo()
    {
        EseguiSuSta(() =>
        {
            var fake = new FakeCanvasController(CreaSnapshot(null));
            using var canvas = CreaCanvas(fake);
            var tool = new StrumentoPreview();
            canvas.UsaStrumento(tool);
            var invalidazioni = 0;
            canvas.Invalidated += (_, _) => invalidazioni++;

            tool.NotificaPreview();

            Assert.True(invalidazioni > 0);
        });
    }

    [Fact]
    public void Canvas_EliminaSelezionataAnnullaPreviewPrimaDiEliminare()
    {
        EseguiSuSta(() =>
        {
            var entita = CreaEntita(
                1,
                "Punto",
                ColoreRosso,
                new Coordinate2D(0, 0));
            var fake = new FakeCanvasController(CreaSnapshot(1, entita));
            using var canvas = CreaCanvas(fake);
            var tool = new StrumentoPreview
            {
                EntitaAnteprima = CreaEntita(
                    1,
                    "Punto",
                    ColoreRosso,
                    new Coordinate2D(2, 0))
            };
            canvas.UsaStrumento(tool);

            Assert.True(canvas.EliminaEntitaSelezionata());

            Assert.Equal(1, tool.Annullamenti);
            Assert.Equal(1, fake.ChiamateElimina);
        });
    }

    [Fact]
    public void Canvas_GeometriaNonValidaNonInterrompeRendering()
    {
        EseguiSuSta(() =>
        {
            var valida = CreaEntita(
                10,
                "Punto",
                ColoreRosso,
                new Coordinate2D(2, 2));
            var lineaIncompleta = CreaEntita(
                11,
                "Linea",
                ColoreVerde,
                new Coordinate2D(0, 0));
            var puntoNonFinito = CreaEntita(
                12,
                "Punto",
                ColoreVerde,
                new Coordinate2D(double.NaN, 1));
            var poligonoNonFinito = CreaEntita(
                13,
                "Triangolo",
                ColoreVerde,
                new Coordinate2D(0, 0),
                new Coordinate2D(1, 0),
                new Coordinate2D(double.PositiveInfinity, 1));
            var tipoSconosciuto = CreaEntita(
                14,
                "Cerchio",
                ColoreVerde,
                new Coordinate2D(0, 0));
            var fake = new FakeCanvasController(CreaSnapshot(
                null,
                valida,
                lineaIncompleta,
                puntoNonFinito,
                poligonoNonFinito,
                tipoSconosciuto));
            using var canvas = CreaCanvas(fake);
            using var bitmap = Disegna(canvas);

            Assert.True(ColorePresente(
                bitmap,
                canvas.WorldToScreen(2, 2),
                5,
                DrawingColor.FromArgb(ColoreRosso),
                30));
        });
    }

    [Fact]
    public void Canvas_DisposeRimuoveSottoscrizioniController()
    {
        EseguiSuSta(() =>
        {
            var fake = new FakeCanvasController(CreaSnapshot(null));
            var canvas = CreaCanvas(fake);
            Assert.Equal(1, fake.IscrittiStatoCambiato);
            Assert.Equal(1, fake.IscrittiMessaggio);

            canvas.Dispose();

            Assert.Equal(0, fake.IscrittiStatoCambiato);
            Assert.Equal(0, fake.IscrittiMessaggio);
            var punto = CreaEntita(
                1,
                "Punto",
                ColoreRosso,
                new Coordinate2D(0, 0));
            fake.CambiaSnapshot(CreaSnapshot(1, punto));
            Assert.Null(canvas.EntitaSelezionata);
        });
    }

    [Fact]
    public void Canvas_DisposeDuranteDragMoveTool_RilasciaSottoscrizioniPreviewECattura()
    {
        EseguiSuSta(() =>
        {
            var entita = CreaEntita(
                7,
                "Punto",
                ColoreVerde,
                new Coordinate2D(1, 2));
            var fake = new FakeCanvasController(CreaSnapshot(7, entita));
            var canvas = CreaCanvas(fake);
            Assert.Equal(1, fake.IscrittiStatoCambiato);

            var moveTool = new MoveTool(fake);
            var catturaRichieste = new List<bool>();
            moveTool.MouseCaptureRequested += catturaRichieste.Add;
            canvas.UsaStrumento(moveTool);
            Assert.Equal(1, fake.IscrittiStatoCambiato);

            var handle = canvas.Handle;
            InviaMouseDown(handle, canvas, 1, 2);
            InviaMouseMove(handle, canvas, 4, 5);

            Assert.NotNull(moveTool.EntitaAnteprima);
            Assert.Equal(2, fake.IscrittiStatoCambiato);
            Assert.True(canvas.Capture);
            Assert.Equal(new[] { true }, catturaRichieste);

            canvas.Dispose();

            Assert.Equal(0, fake.IscrittiStatoCambiato);
            Assert.Equal(0, fake.IscrittiMessaggio);
            Assert.Null(moveTool.EntitaAnteprima);
            Assert.False(canvas.Capture);
            Assert.Equal(new[] { true, false }, catturaRichieste);
        });
    }

    [Fact]
    public void Canvas_GestisceMouseCatturaCambioStrumentoEAnnullamento()
    {
        EseguiSuSta(() =>
        {
            var fake = new FakeCanvasController(CreaSnapshot(null));
            using var canvas = CreaCanvas(fake);
            var stato = new List<string>();
            canvas.StatusChanged += stato.Add;
            var strumento = new StrumentoInterattivo();
            canvas.UsaStrumento(strumento);

            Assert.Contains("Strumento attivo.", stato);
            var handle = canvas.Handle;

            InviaMouseDown(handle, canvas, 1, 2);
            Assert.Single(strumento.Down);
            Assert.Equal(1, strumento.Down[0].Mondo.X, 6);
            Assert.Equal(2, strumento.Down[0].Mondo.Y, 6);
            Assert.True(canvas.Capture);

            InviaMouseMove(handle, canvas, 3, 4);
            Assert.Single(strumento.Move);

            InviaMouseUp(handle, canvas, 3, 4);
            Assert.Single(strumento.Up);
            Assert.False(canvas.Capture);

            canvas.AnnullaOperazione();
            Assert.Equal(1, strumento.Annullamenti);

            var secondo = new StrumentoInterattivo();
            canvas.UsaStrumento(secondo);
            Assert.Equal(2, strumento.Annullamenti);

            InviaMouseDown(handle, canvas, 0, 0);
            Assert.Single(secondo.Down);

            secondo.RichiediCattura(true);
            Assert.True(canvas.Capture);
            canvas.Capture = false;
            Assert.Equal(1, secondo.Annullamenti);

            strumento.EmettiStato("stato strumento");
            Assert.DoesNotContain("stato strumento", stato);
            secondo.EmettiStato("stato secondo");
            Assert.Contains("stato secondo", stato);
        });
    }

    [Fact]
    public void CanvasControl_NonDipendeDalModelNeDaInterfacceLegacy()
    {
        var tipo = typeof(CanvasControl);
        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametri = costruttore.GetParameters();
        Assert.Single(parametri);
        Assert.Equal(typeof(IEditorController), parametri[0].ParameterType);

        var campoController = tipo.GetField(
            "controller",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campoController);
        Assert.Equal(typeof(IEditorController), campoController!.FieldType);
        var proprietaSelezionata = tipo.GetProperty(
            "EntitaSelezionata",
            BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(proprietaSelezionata);
        Assert.Equal(typeof(EntitaViewData), proprietaSelezionata!.PropertyType);

        var tipi = new List<Type>();
        tipi.AddRange(tipo
            .GetFields(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(campo => campo.FieldType));
        tipi.AddRange(tipo
            .GetProperties(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(proprieta => proprieta.PropertyType));
        tipi.AddRange(tipo
            .GetEvents(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(evento => evento.EventHandlerType!));
        tipi.AddRange(tipo
            .GetConstructors()
            .SelectMany(ctor => ctor.GetParameters())
            .Select(parametro => parametro.ParameterType));
        foreach (var metodo in tipo.GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            tipi.Add(metodo.ReturnType);
            tipi.AddRange(metodo
                .GetParameters()
                .Select(parametro => parametro.ParameterType));
        }

        var tipiEspansi = tipi.SelectMany(EspandiTipi).ToArray();
        Assert.DoesNotContain(
            tipiEspansi,
            t => t.Namespace == "MiniCAD_OOP.Models");
        Assert.DoesNotContain(typeof(EditorController), tipiEspansi);
        Assert.DoesNotContain(
            tipiEspansi,
            t => t.FullName == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(typeof(IEntityPreviewTool), tipiEspansi);
        Assert.DoesNotContain(typeof(IEntityMovingTool), tipiEspansi);
        Assert.DoesNotContain(typeof(ISelectionTool), tipiEspansi);
        Assert.DoesNotContain(typeof(IEntityCreatingTool), tipiEspansi);
    }

    private static void VerificaRenderingEntita(
        string tipo,
        Coordinate2D[] vertici,
        Coordinate2D puntoCampione)
    {
        EseguiSuSta(() =>
        {
            var entita = CreaEntita(1, tipo, ColoreRosso, vertici);
            var fake = new FakeCanvasController(CreaSnapshot(null, entita));
            using var canvas = CreaCanvas(fake);
            using var bitmap = Disegna(canvas);

            Assert.True(ColorePresente(
                bitmap,
                canvas.WorldToScreen(puntoCampione.X, puntoCampione.Y),
                5,
                DrawingColor.FromArgb(ColoreRosso),
                30));
        });
    }

    private static EntitaViewData CreaEntita(
        int id,
        string tipo,
        int coloreArgb,
        params Coordinate2D[] vertici)
    {
        return new EntitaViewData(
            id,
            $"Entità {id}",
            tipo,
            coloreArgb,
            "Principale",
            vertici);
    }

    private static EditorSnapshot CreaSnapshot(
        int? idEntitaSelezionata,
        params EntitaViewData[] entita)
    {
        return new EditorSnapshot(
            entita,
            new[] { new LayerViewData("Principale", true, null) },
            "Principale",
            idEntitaSelezionata);
    }

    private static CanvasControl CreaCanvas(IEditorController controller)
    {
        var canvas = new CanvasControl(controller)
        {
            ClientSize = new Size(DimensioneCanvas, DimensioneCanvas)
        };
        _ = canvas.Handle;
        return canvas;
    }

    private static Bitmap Disegna(CanvasControl canvas)
    {
        var bitmap = new Bitmap(
            canvas.ClientSize.Width,
            canvas.ClientSize.Height);
        canvas.DrawToBitmap(
            bitmap,
            new Rectangle(Point.Empty, canvas.ClientSize));
        return bitmap;
    }

    private static bool ColorePresente(
        Bitmap bitmap,
        PointF centro,
        float raggio,
        DrawingColor atteso,
        int tolleranza)
    {
        var minimoX = Math.Max(0, (int)Math.Floor(centro.X - raggio));
        var massimoX = Math.Min(
            bitmap.Width - 1,
            (int)Math.Ceiling(centro.X + raggio));
        var minimoY = Math.Max(0, (int)Math.Floor(centro.Y - raggio));
        var massimoY = Math.Min(
            bitmap.Height - 1,
            (int)Math.Ceiling(centro.Y + raggio));

        for (var y = minimoY; y <= massimoY; y++)
        {
            for (var x = minimoX; x <= massimoX; x++)
            {
                var colore = bitmap.GetPixel(x, y);
                var distanza = Math.Abs(colore.R - atteso.R)
                    + Math.Abs(colore.G - atteso.G)
                    + Math.Abs(colore.B - atteso.B);
                if (distanza <= tolleranza)
                {
                    return true;
                }
            }
        }

        return false;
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

    private static IEnumerable<Type> EspandiTipi(Type tipo)
    {
        yield return tipo;

        if (tipo.HasElementType)
        {
            foreach (var interno in EspandiTipi(tipo.GetElementType()!))
            {
                yield return interno;
            }
        }

        if (tipo.IsGenericType)
        {
            foreach (var argomento in tipo.GetGenericArguments())
            {
                foreach (var interno in EspandiTipi(argomento))
                {
                    yield return interno;
                }
            }
        }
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

    private sealed class FakeCanvasController : IEditorController
    {
        private Action<EditorSnapshot>? statoCambiato;
        private Action<string>? messaggio;

        public FakeCanvasController(EditorSnapshot? snapshot)
        {
            Snapshot = snapshot;
        }

        public event Action<EditorSnapshot>? StatoCambiato
        {
            add => statoCambiato += value;
            remove => statoCambiato -= value;
        }

        public event Action<string>? Messaggio
        {
            add => messaggio += value;
            remove => messaggio -= value;
        }

        public EditorSnapshot? Snapshot { get; private set; }

        public int IscrittiStatoCambiato =>
            statoCambiato?.GetInvocationList().Length ?? 0;

        public int IscrittiMessaggio =>
            messaggio?.GetInvocationList().Length ?? 0;

        public int ChiamateElimina { get; private set; }

        public EditorSnapshot GetSnapshot() => Snapshot!;

        public void CambiaSnapshot(EditorSnapshot? snapshot)
        {
            Snapshot = snapshot;
            statoCambiato?.Invoke(snapshot!);
        }

        public void EmettiMessaggio(string testo)
        {
            messaggio?.Invoke(testo);
        }

        public bool CreaPunto(Coordinate2D posizione) =>
            throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) =>
            throw new NotSupportedException();

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool SelezionaPerId(int? idEntita) =>
            throw new NotSupportedException();

        public bool SpostaSelezionata(double deltaX, double deltaY) =>
            throw new NotSupportedException();

        public bool EliminaSelezionata()
        {
            ChiamateElimina++;
            return true;
        }

        public bool CreaLayer(string nome) =>
            throw new NotSupportedException();

        public bool ImpostaLayerCorrentePerNome(string nomeLayer) =>
            throw new NotSupportedException();

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile) =>
            throw new NotSupportedException();

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb) =>
            throw new NotSupportedException();

        public bool AssegnaSelezionataAlLayerCorrente() =>
            throw new NotSupportedException();
    }

    private sealed class StrumentoPreview : IDrawingTool, IPreviewDrawingTool
    {
        public event Action<string>? StatusChanged
        {
            add { }
            remove { }
        }

        public event Action? PreviewChanged;

        public EntitaViewData? EntitaAnteprima { get; set; }

        public int Annullamenti { get; private set; }

        public void OnMouseDown(PosizionePuntatore posizione)
        {
        }

        public void OnMouseMove(PosizionePuntatore posizione)
        {
        }

        public void DrawPreview(
            Graphics graphics,
            Func<CoordinateMondo, PointF> worldToScreen)
        {
            if (EntitaAnteprima is null || EntitaAnteprima.Vertici.Count == 0)
            {
                return;
            }

            var vertice = EntitaAnteprima.Vertici[0];
            var centro = worldToScreen(new CoordinateMondo(
                vertice.X,
                vertice.Y));
            using var pennello = new SolidBrush(
                DrawingColor.FromArgb(EntitaAnteprima.ColoreArgb));
            graphics.FillEllipse(
                pennello,
                centro.X - 4,
                centro.Y - 4,
                8,
                8);
        }

        public void Cancel()
        {
            Annullamenti++;
        }

        public void NotificaPreview()
        {
            PreviewChanged?.Invoke();
        }
    }

    private sealed class StrumentoConSoloPreview : IDrawingTool, IPreviewDrawingTool
    {
        public event Action<string>? StatusChanged
        {
            add { }
            remove { }
        }

        public event Action? PreviewChanged
        {
            add { }
            remove { }
        }

        public void OnMouseDown(PosizionePuntatore posizione)
        {
        }

        public void OnMouseMove(PosizionePuntatore posizione)
        {
        }

        public void DrawPreview(
            Graphics graphics,
            Func<CoordinateMondo, PointF> worldToScreen)
        {
        }

        public void Cancel()
        {
        }
    }

    private sealed class StrumentoInterattivo :
        IDrawingTool,
        IMouseUpDrawingTool,
        IMouseCaptureDrawingTool
    {
        public event Action<string>? StatusChanged;

        public event Action<bool>? MouseCaptureRequested;

        public List<PosizionePuntatore> Down { get; } = new();

        public List<PosizionePuntatore> Move { get; } = new();

        public List<PosizionePuntatore> Up { get; } = new();

        public int Annullamenti { get; private set; }

        public void OnMouseDown(PosizionePuntatore posizione)
        {
            Down.Add(posizione);
            MouseCaptureRequested?.Invoke(true);
        }

        public void OnMouseMove(PosizionePuntatore posizione)
        {
            Move.Add(posizione);
        }

        public void OnMouseUp(PosizionePuntatore posizione)
        {
            Up.Add(posizione);
            MouseCaptureRequested?.Invoke(false);
        }

        public void DrawPreview(
            Graphics graphics,
            Func<CoordinateMondo, PointF> worldToScreen)
        {
        }

        public void Cancel()
        {
            Annullamenti++;
        }

        public void RichiediCattura(bool attiva)
        {
            MouseCaptureRequested?.Invoke(attiva);
        }

        public void EmettiStato(string messaggio)
        {
            StatusChanged?.Invoke(messaggio);
        }
    }
}
