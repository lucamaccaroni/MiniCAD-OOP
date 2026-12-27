using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using MiniCAD_OOP.Models;
using MiniCAD_OOP.Services;
using MiniCAD_OOP.Services.Contracts;
using MiniCAD_OOP.WinForms;
using MiniCAD_OOP.WinForms.Tools;

namespace MiniCAD_OOP.WinForms.Tests;

public class SelectionMoveIntegrationTests
{
    private const uint WmMouseMove = 0x0200;
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;
    private const string MessaggioNessunaSelezione = "Nessuna entità selezionata.";
    private static readonly nint MkLeftButton = (nint)0x0001;
    private static readonly Func<CoordinateMondo, PointF> ProiezioneScalaDieci = coordinate =>
        new(
            (float)(coordinate.X * 10 + 50),
            (float)(coordinate.Y * 10 + 50));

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
        var controller = new EditorController(documento);

        using var canvas = new CanvasControl(controller)
        {
            ClientSize = new Size(320, 320)
        };
        var selectionTool = new SelectionTool(
            controller,
            coordinate => canvas.WorldToScreen(coordinate.X, coordinate.Y));
        canvas.UsaStrumento(selectionTool);
        var handle = canvas.Handle;

        InviaMouseDown(handle, canvas, 2, 3);

        Assert.True(canvas.HaSelezione);
        var selezionata = Assert.IsType<EntitaViewData>(canvas.EntitaSelezionata);
        Assert.Equal(42, selezionata.Id);
        Assert.Equal("Punto di prova", selezionata.Nome);
        Assert.Equal(
            new[] { new Coordinate2D(2, 3) },
            selezionata.Vertici);
        Assert.Single(documento.Entita);
        Assert.Equal(2, puntoIniziale.X);
        Assert.Equal(3, puntoIniziale.Y);

        var moveTool = new MoveTool(controller);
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
        var selezionataDopo = Assert.IsType<EntitaViewData>(canvas.EntitaSelezionata);
        Assert.Equal(42, selezionataDopo.Id);
        Assert.Equal(
            new[] { new Coordinate2D(5, 1) },
            selezionataDopo.Vertici);
        Assert.True(canvas.HaSelezione);
        Assert.Equal(2, puntoIniziale.X);
        Assert.Equal(3, puntoIniziale.Y);
    }

    [Fact]
    public void MoveTool_SpostaTutteLeGeometrieTramiteControllerReale()
    {
        EseguiSuThreadSta(VerificaSpostamentoTutteLeGeometrie);
    }

    [Fact]
    public void MoveTool_AnteprimaDTO_PreservaMetadatiEOrdineSenzaModificareModel()
    {
        EseguiSuThreadSta(VerificaAnteprimaDTO);
    }

    private static void VerificaSpostamentoTutteLeGeometrie()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Spostamento geometrie");
        var punto = new Punto(10, "Punto", Colore.Verde, layer, 1, 2);
        var linea = new Linea(
            11,
            "Linea",
            Colore.Rosso,
            layer,
            new Punto(101, "Estremo 1", Colore.Rosso, layer, 0, 0),
            new Punto(102, "Estremo 2", Colore.Rosso, layer, 4, 0));
        var triangolo = new Triangolo(
            12,
            "Triangolo",
            Colore.Giallo,
            layer,
            new[]
            {
                new Punto(103, "V1", Colore.Giallo, layer, 0, 0),
                new Punto(104, "V2", Colore.Giallo, layer, 6, 0),
                new Punto(105, "V3", Colore.Giallo, layer, 0, 4)
            });
        var rettangolo = new Rettangolo(
            13,
            "Rettangolo",
            Colore.Ciano,
            layer,
            new[]
            {
                new Punto(106, "V1", Colore.Ciano, layer, 10, 0),
                new Punto(107, "V2", Colore.Ciano, layer, 18, 0),
                new Punto(108, "V3", Colore.Ciano, layer, 18, 3),
                new Punto(109, "V4", Colore.Ciano, layer, 10, 3)
            });
        var quadrato = new Quadrato(
            14,
            "Quadrato",
            Colore.Magenta,
            layer,
            new[]
            {
                new Punto(110, "V1", Colore.Magenta, layer, 20, 0),
                new Punto(111, "V2", Colore.Magenta, layer, 24, 0),
                new Punto(112, "V3", Colore.Magenta, layer, 24, 4),
                new Punto(113, "V4", Colore.Magenta, layer, 20, 4)
            });
        documento.AggiungiEntita(punto);
        documento.AggiungiEntita(linea);
        documento.AggiungiEntita(triangolo);
        documento.AggiungiEntita(rettangolo);
        documento.AggiungiEntita(quadrato);
        var controller = new EditorController(documento);
        var iniziale = controller.GetSnapshot();
        var casi = new (int Id, double DeltaX, double DeltaY)[]
        {
            (10, 2, 3),
            (11, -1.5, 2.5),
            (12, -1, 2),
            (13, 2, -4),
            (14, -3, 1)
        };

        foreach (var (id, deltaX, deltaY) in casi)
        {
            Assert.True(controller.SelezionaPerId(id));
            var prima = iniziale.EntitaVisibili.Single(entita => entita.Id == id);
            var tool = new MoveTool(controller);
            var catture = new List<bool>();
            var stato = new List<string>();
            tool.MouseCaptureRequested += catture.Add;
            tool.StatusChanged += stato.Add;

            tool.OnMouseDown(CreaPosizioneMondo(10, -5));
            tool.OnMouseMove(CreaPosizioneMondo(10 + deltaX, -5 + deltaY));
            Assert.NotNull(tool.EntitaAnteprima);
            tool.OnMouseUp(CreaPosizioneMondo(10 + deltaX, -5 + deltaY));

            Assert.Equal(new[] { true, false }, catture);
            Assert.Single(stato);
            Assert.Null(tool.EntitaAnteprima);
            Assert.Equal(
                $"Sposta {prima.Nome}: trascina e rilascia, oppure premi Esc.",
                stato[0]);
            Assert.Equal(id, controller.GetSnapshot().IdEntitaSelezionata);
            Assert.Equal(5, documento.Entita.Count);

            var dopo = controller.GetSnapshot().EntitaVisibili
                .Single(entita => entita.Id == id);
            Assert.Equal(prima.Tipo, dopo.Tipo);
            Assert.Equal(prima.Nome, dopo.Nome);
            Assert.Equal(prima.ColoreArgb, dopo.ColoreArgb);
            Assert.Equal(prima.NomeLayer, dopo.NomeLayer);
            Assert.Equal(
                prima.Vertici.Select(vertice => new Coordinate2D(
                    vertice.X + deltaX,
                    vertice.Y + deltaY)),
                dopo.Vertici);
        }
    }

    private static void VerificaAnteprimaDTO()
    {
        var layer = new Layer("Layer personalizzato");
        var documento = new DocumentoCAD("Anteprima DTO");
        var iniziale = new Rettangolo(
            77,
            "Rettangolo personalizzato",
            Colore.Ciano,
            layer,
            new[]
            {
                new Punto(201, "V1", Colore.Ciano, layer, 10, 20),
                new Punto(202, "V2", Colore.Ciano, layer, 30, 20),
                new Punto(203, "V3", Colore.Ciano, layer, 30, 40),
                new Punto(204, "V4", Colore.Ciano, layer, 10, 40)
            });
        documento.AggiungiEntita(iniziale);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(77));
        var dtoIniziale = controller.GetSnapshot().EntitaVisibili
            .Single(entita => entita.Id == 77);
        var tool = new MoveTool(controller);
        var eventiAnteprima = 0;
        tool.PreviewChanged += () => eventiAnteprima++;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        Assert.Equal(0, eventiAnteprima);
        tool.OnMouseMove(CreaPosizioneMondo(3, -2));

        var anteprima = Assert.IsType<EntitaViewData>(tool.EntitaAnteprima);
        Assert.Equal(1, eventiAnteprima);
        Assert.NotSame(dtoIniziale, anteprima);
        Assert.NotSame(dtoIniziale.Vertici, anteprima.Vertici);
        Assert.Equal(77, anteprima.Id);
        Assert.Equal("Rettangolo personalizzato", anteprima.Nome);
        Assert.Equal("Rettangolo", anteprima.Tipo);
        Assert.Equal(dtoIniziale.ColoreArgb, anteprima.ColoreArgb);
        Assert.Equal("Layer personalizzato", anteprima.NomeLayer);
        Assert.Equal(
            dtoIniziale.Vertici.Select(vertice => new Coordinate2D(
                vertice.X + 3,
                vertice.Y - 2)),
            anteprima.Vertici);
        Assert.Equal(new Coordinate2D(13, 18), anteprima.Vertici[0]);
        Assert.Equal(new Coordinate2D(33, 18), anteprima.Vertici[1]);
        Assert.Equal(new Coordinate2D(33, 38), anteprima.Vertici[2]);
        Assert.Equal(new Coordinate2D(13, 38), anteprima.Vertici[3]);
        Assert.Equal(new Coordinate2D(10, 20), dtoIniziale.Vertici[0]);
        Assert.Equal(new Coordinate2D(30, 20), dtoIniziale.Vertici[1]);
        Assert.Equal(new Coordinate2D(30, 40), dtoIniziale.Vertici[2]);
        Assert.Equal(new Coordinate2D(10, 40), dtoIniziale.Vertici[3]);
        Assert.Same(iniziale, Assert.Single(documento.Entita));
        Assert.Equal(10, iniziale.Vertici[0].X);
        Assert.Equal(20, iniziale.Vertici[0].Y);
        Assert.Same(iniziale, controller.EntitaSelezionata);

        tool.OnMouseMove(CreaPosizioneMondo(3, -2));
        Assert.Equal(1, eventiAnteprima);
        tool.OnMouseMove(CreaPosizioneMondo(4, -2));
        Assert.Equal(2, eventiAnteprima);
        Assert.Equal(new Coordinate2D(14, 18), tool.EntitaAnteprima!.Vertici[0]);
        Assert.Same(iniziale, Assert.Single(documento.Entita));

        tool.Cancel();
        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal(3, eventiAnteprima);
        Assert.Same(iniziale, Assert.Single(documento.Entita));
        Assert.Equal(10, iniziale.Vertici[0].X);
    }

    [Fact]
    public void MoveTool_MouseUp_ChiamaSpostaSelezionataUnaVoltaConDeltaMondo()
    {
        EseguiSuThreadSta(VerificaRilascioMouse);
    }

    [Fact]
    public void MoveTool_DeltaZero_NonChiamaControllerENonSostituisceEntita()
    {
        EseguiSuThreadSta(VerificaDeltaZero);
    }

    private static void VerificaRilascioMouse()
    {
        var entita = new EntitaViewData(
            9,
            "Linea di prova",
            "Linea",
            unchecked((int)0xFFFF0000),
            "Principale",
            new[]
            {
                new Coordinate2D(0, 0),
                new Coordinate2D(4, 1)
            });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(9, entita));
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(1, 2));
        Assert.Equal(new[] { true }, catture);
        Assert.Equal(
            "Sposta Linea di prova: trascina e rilascia, oppure premi Esc.",
            stato[^1]);
        tool.OnMouseMove(CreaPosizioneMondo(4, 6));
        tool.OnMouseMove(CreaPosizioneMondo(5, 7));
        Assert.Empty(fake.ChiamateSposta);
        Assert.Equal(new[] { true }, catture);
        Assert.NotNull(tool.EntitaAnteprima);

        tool.OnMouseUp(CreaPosizioneMondo(5, 7));

        var chiamata = Assert.Single(fake.ChiamateSposta);
        Assert.Equal(4, chiamata.DeltaX);
        Assert.Equal(5, chiamata.DeltaY);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Single(stato);

        tool.OnMouseUp(CreaPosizioneMondo(8, 9));
        Assert.Single(fake.ChiamateSposta);
        Assert.Equal(2, catture.Count);
        Assert.Single(stato);
    }

    private static void VerificaDeltaZero()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Delta zero");
        var punto = new Punto(1, "Punto", Colore.Verde, layer, 2, 3);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(1));
        var tool = new MoveTool(controller);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(4, 5));
        Assert.NotNull(tool.EntitaAnteprima);
        tool.OnMouseMove(CreaPosizioneMondo(0, 0));
        Assert.Null(tool.EntitaAnteprima);
        tool.OnMouseUp(CreaPosizioneMondo(0, 0));

        Assert.Equal("Nessuno spostamento applicato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal(2, punto.X);
        Assert.Equal(3, punto.Y);
        Assert.Same(punto, controller.EntitaSelezionata);
    }

    [Fact]
    public void MoveTool_CoordinateNonFinite_GestisceStartPreviewERilascio()
    {
        EseguiSuThreadSta(VerificaCoordinateNonFiniteMove);
    }

    [Fact]
    public void MoveTool_CoordinateRisultantiNonFinite_NonMostraAnteprima()
    {
        EseguiSuThreadSta(VerificaCoordinateRisultantiNonFinite);
    }

    [Fact]
    public void MoveTool_SenzaSelezioneVisibile_NonAvviaDrag()
    {
        EseguiSuThreadSta(VerificaAvvioSenzaSelezione);
    }

    private static void VerificaCoordinateNonFiniteMove()
    {
        var entita = new EntitaViewData(
            10,
            "Punto limite",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(1, 2) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(10, entita));
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(double.NaN, 0));
        Assert.Equal(
            "Coordinate non valide: lo spostamento non è iniziato.",
            stato[^1]);
        Assert.Empty(catture);
        Assert.Null(tool.EntitaAnteprima);

        tool.OnMouseDown(CreaPosizioneMondo(1, 2));
        Assert.Equal(new[] { true }, catture);
        tool.OnMouseMove(CreaPosizioneMondo(4, 5));
        Assert.NotNull(tool.EntitaAnteprima);
        tool.OnMouseMove(CreaPosizioneMondo(double.NaN, 5));
        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal(
            "Coordinate non valide: la preview è stata rimossa.",
            stato[^1]);
        var quantitaStato = stato.Count;
        tool.OnMouseMove(CreaPosizioneMondo(double.PositiveInfinity, 5));
        Assert.Equal(quantitaStato, stato.Count);
        Assert.Null(tool.EntitaAnteprima);

        tool.OnMouseMove(CreaPosizioneMondo(3, 4));
        Assert.NotNull(tool.EntitaAnteprima);
        tool.OnMouseUp(CreaPosizioneMondo(double.NaN, 4));
        Assert.Equal(
            "Spostamento annullato: coordinate non valide.",
            stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Empty(fake.ChiamateSposta);

        var fakeDelta = new FakeMoveController(
            CreaSnapshotSelezionata(10, entita));
        var toolDelta = new MoveTool(fakeDelta);
        var statoDelta = new List<string>();
        var cattureDelta = new List<bool>();
        toolDelta.StatusChanged += statoDelta.Add;
        toolDelta.MouseCaptureRequested += cattureDelta.Add;

        toolDelta.OnMouseDown(CreaPosizioneMondo(double.MaxValue, 0));
        toolDelta.OnMouseMove(CreaPosizioneMondo(double.MaxValue / 2, 0));
        Assert.NotNull(toolDelta.EntitaAnteprima);
        toolDelta.OnMouseMove(CreaPosizioneMondo(-double.MaxValue, 0));
        Assert.Null(toolDelta.EntitaAnteprima);
        Assert.Equal(
            "Spostamento non valido: la preview è stata rimossa.",
            statoDelta[^1]);
        toolDelta.OnMouseUp(CreaPosizioneMondo(-double.MaxValue, 0));
        Assert.Equal(
            "Spostamento annullato: coordinate non valide.",
            statoDelta[^1]);
        Assert.Equal(new[] { true, false }, cattureDelta);
        Assert.Empty(fakeDelta.ChiamateSposta);
    }

    private static void VerificaCoordinateRisultantiNonFinite()
    {
        var entita = new EntitaViewData(
            8,
            "Punto enorme",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(double.MaxValue, 0) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(8, entita));
        var tool = new MoveTool(fake);
        var stato = new List<string>();
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(double.MaxValue, 0));

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal(
            "Spostamento non valido: la preview è stata rimossa.",
            stato[^1]);
        var quantitaStato = stato.Count;
        tool.OnMouseMove(CreaPosizioneMondo(double.MaxValue, 0));
        Assert.Equal(quantitaStato, stato.Count);
        tool.Cancel();
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Empty(fake.ChiamateSposta);
    }

    private static void VerificaAvvioSenzaSelezione()
    {
        var entita = new EntitaViewData(
            5,
            "Punto visibile",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(0, 0) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(null, entita));
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        Assert.Equal(
            "Seleziona un'entità prima di spostarla.",
            stato[^1]);
        Assert.Empty(catture);
        Assert.Null(tool.EntitaAnteprima);

        fake.Snapshot = CreaSnapshotSelezionata(99, entita);
        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        Assert.Equal(
            "Seleziona un'entità prima di spostarla.",
            stato[^1]);
        Assert.Empty(catture);

        fake.Snapshot = CreaSnapshotSelezionata(5, entita);
        tool.OnMouseDown(CreaPosizioneMondo(double.PositiveInfinity, 0));
        Assert.Equal(
            "Coordinate non valide: lo spostamento non è iniziato.",
            stato[^1]);
        Assert.Empty(catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Empty(fake.ChiamateSposta);
    }

    [Fact]
    public void MoveTool_Cancel_RimuoveAnteprimaERilasciaCatturaSoloSeAttivo()
    {
        EseguiSuThreadSta(VerificaAnnullamento);
    }

    [Fact]
    public void MoveTool_PerditaSelezioneDuranteMouseMove_AnnullaDrag()
    {
        EseguiSuThreadSta(VerificaPerditaSelezioneDuranteMovimento);
    }

    [Fact]
    public void MoveTool_PerditaSelezionePrimaDelRilascio_NonSposta()
    {
        EseguiSuThreadSta(VerificaPerditaSelezionePrimaDelRilascio);
    }

    private static void VerificaAnnullamento()
    {
        var entita = new EntitaViewData(
            5,
            "Punto da annullare",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(1, 1) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(5, entita));
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        var anteprime = 0;
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;
        tool.PreviewChanged += () => anteprime++;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 3));
        Assert.NotNull(tool.EntitaAnteprima);
        Assert.Equal(1, anteprime);

        tool.Cancel();

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal(2, anteprime);
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Empty(fake.ChiamateSposta);

        var quantitaStato = stato.Count;
        var quantitaCatture = catture.Count;
        tool.Cancel();
        tool.OnMouseUp(CreaPosizioneMondo(2, 3));
        tool.OnMouseMove(CreaPosizioneMondo(3, 4));
        Assert.Equal(quantitaStato, stato.Count);
        Assert.Equal(quantitaCatture, catture.Count);
        Assert.Equal(2, anteprime);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Empty(fake.ChiamateSposta);
    }

    private static void VerificaPerditaSelezioneDuranteMovimento()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Perdita selezione");
        var punto = new Punto(1, "Punto", Colore.Verde, layer, 5, 5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(1));
        var tool = new MoveTool(controller);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 2));
        Assert.NotNull(tool.EntitaAnteprima);
        Assert.True(controller.SelezionaPerId(null));
        tool.OnMouseMove(CreaPosizioneMondo(3, 3));

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal(5, punto.X);
        Assert.Equal(5, punto.Y);

        var quantitaStato = stato.Count;
        tool.OnMouseUp(CreaPosizioneMondo(8, 8));
        Assert.Equal(quantitaStato, stato.Count);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal(5, punto.X);
    }

    private static void VerificaPerditaSelezionePrimaDelRilascio()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Perdita selezione al rilascio");
        var punto = new Punto(1, "Punto", Colore.Verde, layer, 5, 5);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(1));
        var tool = new MoveTool(controller);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 2));
        Assert.NotNull(tool.EntitaAnteprima);
        Assert.True(controller.SelezionaPerId(null));

        tool.OnMouseUp(CreaPosizioneMondo(8, 8));

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(punto, Assert.Single(documento.Entita));
        Assert.Equal(5, punto.X);
        Assert.Equal(5, punto.Y);
    }

    [Fact]
    public void MoveTool_CambioIdDuranteDrag_NonSpostaNeAneNuovaEntita()
    {
        EseguiSuThreadSta(VerificaCambioIdDuranteMovimento);
    }

    [Fact]
    public void MoveTool_CambioIdPrimaDelRilascio_NonSpostaNuovaEntita()
    {
        EseguiSuThreadSta(VerificaCambioIdPrimaDelRilascio);
    }

    private static void VerificaCambioIdDuranteMovimento()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Cambio selezione durante drag");
        var primo = new Punto(1, "Primo", Colore.Verde, layer, 0, 0);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, layer, 10, 10);
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(secondo);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(1));
        var tool = new MoveTool(controller);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 2));
        Assert.NotNull(tool.EntitaAnteprima);
        Assert.True(controller.SelezionaPerId(2));
        tool.OnMouseMove(CreaPosizioneMondo(4, 4));

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Equal(2, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(primo, documento.Entita.Single(entita => entita.Id == 1));
        Assert.Same(secondo, documento.Entita.Single(entita => entita.Id == 2));
        Assert.Equal(0, primo.X);
        Assert.Equal(0, primo.Y);
        Assert.Equal(10, secondo.X);
        Assert.Equal(10, secondo.Y);

        var quantitaStato = stato.Count;
        tool.OnMouseUp(CreaPosizioneMondo(30, 30));
        Assert.Equal(quantitaStato, stato.Count);
        Assert.Equal(10, secondo.X);
        Assert.Equal(10, secondo.Y);
    }

    private static void VerificaCambioIdPrimaDelRilascio()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Cambio selezione prima del rilascio");
        var primo = new Punto(1, "Primo", Colore.Verde, layer, 0, 0);
        var secondo = new Punto(2, "Secondo", Colore.Rosso, layer, 10, 10);
        documento.AggiungiEntita(primo);
        documento.AggiungiEntita(secondo);
        var controller = new EditorController(documento);
        Assert.True(controller.SelezionaPerId(1));
        var tool = new MoveTool(controller);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 2));
        Assert.NotNull(tool.EntitaAnteprima);
        Assert.True(controller.SelezionaPerId(2));
        tool.OnMouseUp(CreaPosizioneMondo(30, 30));

        Assert.Null(tool.EntitaAnteprima);
        Assert.Equal("Spostamento annullato.", stato[^1]);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Equal(2, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(primo, documento.Entita.Single(entita => entita.Id == 1));
        Assert.Same(secondo, documento.Entita.Single(entita => entita.Id == 2));
        Assert.Equal(0, primo.X);
        Assert.Equal(0, primo.Y);
        Assert.Equal(10, secondo.X);
        Assert.Equal(10, secondo.Y);
    }

    [Fact]
    public void MoveTool_ControllerRestituisceFalse_CompletaSenzaNuoviMessaggi()
    {
        EseguiSuThreadSta(VerificaFallimentoController);
    }

    [Fact]
    public void MoveTool_EccezioneController_PropagaERipristinaStato()
    {
        EseguiSuThreadSta(VerificaEccezioneController);
    }

    [Fact]
    public void MoveTool_RispettaContrattoArchitetturaleSenzaModel()
    {
        EseguiSuThreadSta(VerificaArchitetturaMoveTool);
    }

    private static void VerificaFallimentoController()
    {
        var entita = new EntitaViewData(
            3,
            "Punto fallito",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(1, 1) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(3, entita))
        {
            EsitoSposta = false
        };
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 3));
        Assert.NotNull(tool.EntitaAnteprima);
        tool.OnMouseUp(CreaPosizioneMondo(2, 3));

        var chiamata = Assert.Single(fake.ChiamateSposta);
        Assert.Equal(2, chiamata.DeltaX);
        Assert.Equal(3, chiamata.DeltaY);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Single(stato);
        Assert.Equal(
            "Sposta Punto fallito: trascina e rilascia, oppure premi Esc.",
            stato[0]);

        tool.OnMouseUp(CreaPosizioneMondo(5, 5));
        Assert.Single(fake.ChiamateSposta);
        Assert.Equal(2, catture.Count);
        Assert.Single(stato);
    }

    private static void VerificaEccezioneController()
    {
        var entita = new EntitaViewData(
            4,
            "Punto con eccezione",
            "Punto",
            0,
            "Principale",
            new[] { new Coordinate2D(1, 1) });
        var fake = new FakeMoveController(CreaSnapshotSelezionata(4, entita))
        {
            EccezioneSposta = new InvalidOperationException("Errore imprevisto")
        };
        var tool = new MoveTool(fake);
        var catture = new List<bool>();
        var stato = new List<string>();
        tool.MouseCaptureRequested += catture.Add;
        tool.StatusChanged += stato.Add;

        tool.OnMouseDown(CreaPosizioneMondo(0, 0));
        tool.OnMouseMove(CreaPosizioneMondo(2, 3));
        Assert.NotNull(tool.EntitaAnteprima);

        var eccezione = Assert.Throws<InvalidOperationException>(
            () => tool.OnMouseUp(CreaPosizioneMondo(2, 3)));

        Assert.Equal("Errore imprevisto", eccezione.Message);
        var chiamata = Assert.Single(fake.ChiamateSposta);
        Assert.Equal(2, chiamata.DeltaX);
        Assert.Equal(3, chiamata.DeltaY);
        Assert.Equal(new[] { true, false }, catture);
        Assert.Null(tool.EntitaAnteprima);
        Assert.Single(stato);

        tool.OnMouseUp(CreaPosizioneMondo(5, 5));
        Assert.Single(fake.ChiamateSposta);
        Assert.Equal(2, catture.Count);
        Assert.Single(stato);
    }

    private static void VerificaArchitetturaMoveTool()
    {
        var tipo = typeof(MoveTool);
        Assert.Contains(typeof(IDrawingTool), tipo.GetInterfaces());
        Assert.Contains(typeof(IMouseUpDrawingTool), tipo.GetInterfaces());
        Assert.Contains(typeof(IMouseCaptureDrawingTool), tipo.GetInterfaces());
        Assert.Contains(typeof(IPreviewDrawingTool), tipo.GetInterfaces());
        Assert.DoesNotContain(typeof(IEntityPreviewTool), tipo.GetInterfaces());
        Assert.DoesNotContain(typeof(IEntityMovingTool), tipo.GetInterfaces());
        Assert.Null(tipo.GetEvent("MoveRequested"));

        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametri = costruttore.GetParameters();
        Assert.Single(parametri);
        Assert.Equal(typeof(IEditorController), parametri[0].ParameterType);
        Assert.DoesNotContain(
            parametri,
            parametro => parametro.ParameterType.FullName
                == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(
            parametri,
            parametro => parametro.ParameterType == typeof(EditorController));
        Assert.Throws<ArgumentNullException>(() => new MoveTool(null!));

        var campoController = tipo.GetField(
            "controller",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campoController);
        Assert.Equal(typeof(IEditorController), campoController!.FieldType);
        var proprietaAnteprima = tipo.GetProperty(
            "EntitaAnteprima",
            BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(proprietaAnteprima);
        Assert.Equal(typeof(EntitaViewData), proprietaAnteprima!.PropertyType);

        var tipiMembri = new List<Type>();
        tipiMembri.AddRange(tipo
            .GetFields(
                BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(campo => campo.FieldType));
        tipiMembri.AddRange(tipo
            .GetProperties(
                BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(proprieta => proprieta.PropertyType));
        tipiMembri.AddRange(tipo
            .GetEvents(
                BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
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
            tipiMembri.AddRange(metodo
                .GetParameters()
                .Select(parametroMetodo => parametroMetodo.ParameterType));
        }

        var tipiEspansi = tipiMembri.SelectMany(EspandiTipi).ToArray();
        Assert.DoesNotContain(tipiEspansi, t => t.Namespace == "MiniCAD_OOP.Models");
        Assert.DoesNotContain(
            tipiEspansi,
            t => t.FullName == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(typeof(EditorController), tipiEspansi);
    }

    [Fact]
    public void SelectionTool_SelezionaPuntoLineaTriangoloRettangoloEQuadrato()
    {
        EseguiSuThreadSta(VerificaSelezioneTutteLeGeometrie);
    }

    [Fact]
    public void SelectionTool_ClickSuAreaVuota_DeselezionaTramiteControllerReale()
    {
        EseguiSuThreadSta(VerificaDeselezioneAreaVuota);
    }

    [Fact]
    public void SelectionTool_EntitaSuLayerNascosto_NonSelezionata()
    {
        EseguiSuThreadSta(VerificaSelezioneLayerNascosto);
    }

    [Fact]
    public void SelectionTool_TolleranzaSettePixel_UsaConfrontoStretto()
    {
        EseguiSuThreadSta(VerificaTolleranzaSettePixel);
    }

    [Fact]
    public void SelectionTool_EntitaSovrapposte_SelezionaLaPiuRecente()
    {
        EseguiSuThreadSta(VerificaPrioritaEntitaPiuRecente);
    }

    [Fact]
    public void SelectionTool_TraEntitaVicine_SelezionaLaPiuVicina()
    {
        EseguiSuThreadSta(VerificaSelezionePiuVicina);
    }

    [Fact]
    public void SelectionTool_FigureChiuse_ControllaSegmentoDiChiusura()
    {
        EseguiSuThreadSta(VerificaContornoChiuso);
    }

    [Fact]
    public void SelectionTool_CoordinateNonFinite_NonSelezionanoEntita()
    {
        EseguiSuThreadSta(VerificaCoordinateNonFinite);
    }

    [Fact]
    public void SelectionTool_RispettaContrattoArchitetturaleSenzaModel()
    {
        EseguiSuThreadSta(VerificaArchitettura);
    }

    private static void VerificaSelezioneTutteLeGeometrie()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Selezione geometrie");
        var punto = new Punto(10, "Punto selezionabile", Colore.Verde, layer, 0, 0);
        var linea = new Linea(
            11,
            "Linea selezionabile",
            Colore.Rosso,
            layer,
            new Punto(101, "Inizio linea", Colore.Rosso, layer, 4, 0),
            new Punto(102, "Fine linea", Colore.Rosso, layer, 4, 2));
        var triangolo = new Triangolo(
            12,
            "Triangolo selezionabile",
            Colore.Giallo,
            layer,
            new[]
            {
                new Punto(103, "Vertice T1", Colore.Giallo, layer, 8, 0),
                new Punto(104, "Vertice T2", Colore.Giallo, layer, 11, 0),
                new Punto(105, "Vertice T3", Colore.Giallo, layer, 8, 2)
            });
        var rettangolo = new Rettangolo(
            13,
            "Rettangolo selezionabile",
            Colore.Ciano,
            layer,
            new[]
            {
                new Punto(106, "Vertice R1", Colore.Ciano, layer, 14, 0),
                new Punto(107, "Vertice R2", Colore.Ciano, layer, 17, 0),
                new Punto(108, "Vertice R3", Colore.Ciano, layer, 17, 2),
                new Punto(109, "Vertice R4", Colore.Ciano, layer, 14, 2)
            });
        var quadrato = new Quadrato(
            14,
            "Quadrato selezionabile",
            Colore.Magenta,
            layer,
            new[]
            {
                new Punto(110, "Vertice Q1", Colore.Magenta, layer, 20, 0),
                new Punto(111, "Vertice Q2", Colore.Magenta, layer, 22, 0),
                new Punto(112, "Vertice Q3", Colore.Magenta, layer, 22, 2),
                new Punto(113, "Vertice Q4", Colore.Magenta, layer, 20, 2)
            });

        documento.AggiungiEntita(punto);
        documento.AggiungiEntita(linea);
        documento.AggiungiEntita(triangolo);
        documento.AggiungiEntita(rettangolo);
        documento.AggiungiEntita(quadrato);
        var controller = new EditorController(documento);
        var tool = new SelectionTool(controller, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        var casi = new (EntitaGeometrica Entita, Point Schermo)[]
        {
            (punto, new Point(50, 50)),
            (linea, new Point(90, 60)),
            (triangolo, new Point(145, 50)),
            (rettangolo, new Point(205, 50)),
            (quadrato, new Point(260, 50))
        };

        foreach (var (attesa, schermo) in casi)
        {
            tool.OnMouseDown(CreaPosizione(schermo));

            var snapshot = controller.GetSnapshot();
            Assert.Equal(attesa.Id, snapshot.IdEntitaSelezionata);
            Assert.Same(attesa, controller.EntitaSelezionata);
            Assert.Equal($"Selezionata {attesa.Nome}.", status[^1]);
            Assert.Contains(snapshot.EntitaVisibili, dato => dato.Id == attesa.Id);
        }

        tool.OnMouseDown(CreaPosizione(new Point(260, 50)));

        Assert.Equal(quadrato.Id, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Equal($"Selezionata {quadrato.Nome}.", status[^1]);
    }

    private static void VerificaDeselezioneAreaVuota()
    {
        var layer = new Layer("Principale");
        var documento = new DocumentoCAD("Deselezione area vuota");
        var punto = new Punto(42, "Punto di prova", Colore.Blu, layer, 1, 2);
        documento.AggiungiEntita(punto);
        var controller = new EditorController(documento);
        var tool = new SelectionTool(controller, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(60, 70)));

        Assert.Equal(42, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(punto, controller.EntitaSelezionata);

        tool.OnMouseDown(CreaPosizione(new Point(0, 0)));

        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(0, 0)));

        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);
    }

    private static void VerificaSelezioneLayerNascosto()
    {
        var layerVisibile = new Layer("Visibile");
        var layerNascosto = new Layer("Nascosto");
        var documento = new DocumentoCAD("Selezione layer nascosto");
        var visibile = new Punto(1, "Visibile", Colore.Verde, layerVisibile, 0, 0);
        var nascosto = new Punto(2, "Nascosto", Colore.Rosso, layerNascosto, 0, 0);
        var soloNascosto = new Punto(3, "Solo nascosto", Colore.Blu, layerNascosto, 5, 0);
        documento.AggiungiEntita(visibile);
        documento.AggiungiEntita(nascosto);
        documento.AggiungiEntita(soloNascosto);
        var controller = new EditorController(documento);
        Assert.True(controller.ImpostaVisibilitaLayer("Nascosto", false));
        var tool = new SelectionTool(controller, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(50, 50)));

        Assert.Equal(1, controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Same(visibile, controller.EntitaSelezionata);
        Assert.Equal("Selezionata Visibile.", status[^1]);
        Assert.Equal(
            new[] { 1 },
            controller.GetSnapshot().EntitaVisibili.Select(dato => dato.Id));

        tool.OnMouseDown(CreaPosizione(new Point(100, 50)));

        Assert.Null(controller.GetSnapshot().IdEntitaSelezionata);
        Assert.Null(controller.EntitaSelezionata);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);
    }

    private static void VerificaTolleranzaSettePixel()
    {
        var fake = new FakeController(CreaSnapshot(
            new EntitaViewData(
                7,
                "Punto limite",
                "Punto",
                unchecked((int)0xFF0000FF),
                "Principale",
                new[] { new Coordinate2D(0, 0) })));
        var tool = new SelectionTool(fake, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(56, 50)));

        Assert.Equal(new int?[] { 7 }, fake.ChiamateSelezionaPerId);
        Assert.Equal("Selezionata Punto limite.", status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(57, 50)));

        Assert.Equal(new int?[] { 7, null }, fake.ChiamateSelezionaPerId);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(57, 50)));

        Assert.Equal(new int?[] { 7, null, null }, fake.ChiamateSelezionaPerId);
        Assert.Equal(3, fake.GetSnapshotCalls);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);
    }

    private static void VerificaPrioritaEntitaPiuRecente()
    {
        var fake = new FakeController(CreaSnapshot(
            new EntitaViewData(
                1,
                "Vecchia",
                "Punto",
                0,
                "Principale",
                new[] { new Coordinate2D(0, 0) }),
            new EntitaViewData(
                2,
                "Recente",
                "Punto",
                0,
                "Principale",
                new[] { new Coordinate2D(0, 0) })));
        var tool = new SelectionTool(fake, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(50, 50)));

        Assert.Equal(new int?[] { 2 }, fake.ChiamateSelezionaPerId);
        Assert.Equal("Selezionata Recente.", status[^1]);
    }

    private static void VerificaSelezionePiuVicina()
    {
        var fake = new FakeController(CreaSnapshot(
            new EntitaViewData(
                1,
                "Vicina",
                "Punto",
                0,
                "Principale",
                new[] { new Coordinate2D(0, 0) }),
            new EntitaViewData(
                2,
                "Lontana",
                "Punto",
                0,
                "Principale",
                new[] { new Coordinate2D(0, 0.5) })));
        var tool = new SelectionTool(fake, ProiezioneScalaDieci);
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(50, 51)));

        Assert.Equal(new int?[] { 1 }, fake.ChiamateSelezionaPerId);
        Assert.Equal("Selezionata Vicina.", status[^1]);
    }

    private static void VerificaContornoChiuso()
    {
        var fake = new FakeController(CreaSnapshot(
            new EntitaViewData(
                1,
                "Triangolo chiuso",
                "Triangolo",
                0,
                "Principale",
                new[]
                {
                    new Coordinate2D(10, 10),
                    new Coordinate2D(30, 10),
                    new Coordinate2D(20, 30)
                }),
            new EntitaViewData(
                2,
                "Rettangolo chiuso",
                "Rettangolo",
                0,
                "Principale",
                new[]
                {
                    new Coordinate2D(50, 10),
                    new Coordinate2D(80, 10),
                    new Coordinate2D(80, 30),
                    new Coordinate2D(50, 30)
                }),
            new EntitaViewData(
                3,
                "Quadrato chiuso",
                "Quadrato",
                0,
                "Principale",
                new[]
                {
                    new Coordinate2D(100, 10),
                    new Coordinate2D(120, 10),
                    new Coordinate2D(120, 30),
                    new Coordinate2D(100, 30)
                })));
        var tool = new SelectionTool(
            fake,
            coordinate => new PointF((float)coordinate.X, (float)coordinate.Y));
        var status = new List<string>();
        tool.StatusChanged += status.Add;

        tool.OnMouseDown(CreaPosizione(new Point(15, 20)));
        Assert.Equal(1, fake.ChiamateSelezionaPerId[^1]);
        Assert.Equal("Selezionata Triangolo chiuso.", status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(50, 20)));
        Assert.Equal(2, fake.ChiamateSelezionaPerId[^1]);
        Assert.Equal("Selezionata Rettangolo chiuso.", status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(100, 20)));
        Assert.Equal(3, fake.ChiamateSelezionaPerId[^1]);
        Assert.Equal("Selezionata Quadrato chiuso.", status[^1]);

        tool.OnMouseDown(CreaPosizione(new Point(65, 20)));
        Assert.Equal(
            new int?[] { 1, 2, 3, null },
            fake.ChiamateSelezionaPerId);
        Assert.Equal(MessaggioNessunaSelezione, status[^1]);
    }

    private static void VerificaCoordinateNonFinite()
    {
        var casi = new[]
        {
            (
                Entita: new EntitaViewData(
                    1,
                    "Punto non finito",
                    "Punto",
                    0,
                    "Principale",
                    new[] { new Coordinate2D(double.NaN, 0) }),
                Schermo: new Point(50, 50)),
            (
                Entita: new EntitaViewData(
                    2,
                    "Linea non finita",
                    "Linea",
                    0,
                    "Principale",
                    new[]
                    {
                        new Coordinate2D(0, 0),
                        new Coordinate2D(double.PositiveInfinity, 0)
                    }),
                Schermo: new Point(50, 50)),
            (
                Entita: new EntitaViewData(
                    3,
                    "Triangolo non finito",
                    "Triangolo",
                    0,
                    "Principale",
                    new[]
                    {
                        new Coordinate2D(0, 0),
                        new Coordinate2D(10, 0),
                        new Coordinate2D(0, double.NaN)
                    }),
                Schermo: new Point(500, 500)),
            (
                Entita: new EntitaViewData(
                    4,
                    "Rettangolo non finito",
                    "Rettangolo",
                    0,
                    "Principale",
                    new[]
                    {
                        new Coordinate2D(0, 0),
                        new Coordinate2D(10, 0),
                        new Coordinate2D(10, double.NegativeInfinity),
                        new Coordinate2D(0, 10)
                    }),
                Schermo: new Point(500, 500)),
            (
                Entita: new EntitaViewData(
                    5,
                    "Quadrato non finito",
                    "Quadrato",
                    0,
                    "Principale",
                    new[]
                    {
                        new Coordinate2D(0, 0),
                        new Coordinate2D(double.PositiveInfinity, 0),
                        new Coordinate2D(double.PositiveInfinity, 10),
                        new Coordinate2D(0, 10)
                    }),
                Schermo: new Point(500, 500))
        };

        foreach (var (entita, schermo) in casi)
        {
            var fake = new FakeController(CreaSnapshot(entita));
            var tool = new SelectionTool(fake, ProiezioneScalaDieci);
            var status = new List<string>();
            tool.StatusChanged += status.Add;

            tool.OnMouseDown(CreaPosizione(schermo));

            Assert.Equal(new int?[] { null }, fake.ChiamateSelezionaPerId);
            Assert.Equal(MessaggioNessunaSelezione, status[^1]);
        }

        var fakeProiezione = new FakeController(CreaSnapshot(
            new EntitaViewData(
                10,
                "Punto con proiezione non finita",
                "Punto",
                0,
                "Principale",
                new[] { new Coordinate2D(0, 0) })));
        var toolProiezione = new SelectionTool(
            fakeProiezione,
            _ => new PointF(float.NaN, 10));
        var statusProiezione = new List<string>();
        toolProiezione.StatusChanged += statusProiezione.Add;

        toolProiezione.OnMouseDown(CreaPosizione(new Point(50, 50)));

        Assert.Equal(new int?[] { null }, fakeProiezione.ChiamateSelezionaPerId);
        Assert.Equal(MessaggioNessunaSelezione, statusProiezione[^1]);
    }

    private static void VerificaArchitettura()
    {
        var tipo = typeof(SelectionTool);
        Assert.Contains(typeof(IDrawingTool), tipo.GetInterfaces());
        Assert.DoesNotContain(typeof(ISelectionTool), tipo.GetInterfaces());
        Assert.Null(tipo.GetEvent("SelectionChanged"));

        var costruttore = Assert.Single(tipo.GetConstructors());
        var parametri = costruttore.GetParameters();
        Assert.Equal(2, parametri.Length);
        Assert.Equal(typeof(IEditorController), parametri[0].ParameterType);
        Assert.Equal(
            typeof(Func<CoordinateMondo, PointF>),
            parametri[1].ParameterType);
        Assert.DoesNotContain(
            parametri,
            parametro => parametro.ParameterType.FullName
                == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(
            parametri,
            parametro => parametro.ParameterType == typeof(EditorController));

        Assert.Throws<ArgumentNullException>(
            () => new SelectionTool(null!, ProiezioneScalaDieci));
        Assert.Throws<ArgumentNullException>(
            () => new SelectionTool(new FakeController(CreaSnapshot()), null!));

        var campoController = tipo.GetField(
            "controller",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campoController);
        Assert.Equal(typeof(IEditorController), campoController!.FieldType);

        var tipiMembri = new List<Type>();
        tipiMembri.AddRange(tipo
            .GetFields(
                BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(campo => campo.FieldType));
        tipiMembri.AddRange(tipo
            .GetEvents(
                BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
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
            tipiMembri.AddRange(metodo
                .GetParameters()
                .Select(parametroMetodo => parametroMetodo.ParameterType));
        }

        var tipiEspansi = tipiMembri.SelectMany(EspandiTipi).ToArray();
        Assert.DoesNotContain(tipiEspansi, t => t.Namespace == "MiniCAD_OOP.Models");
        Assert.DoesNotContain(
            tipiEspansi,
            t => t.FullName == "MiniCAD_OOP.WinForms.Tools.DrawingToolContext");
        Assert.DoesNotContain(typeof(EditorController), tipiEspansi);
    }

    private static EditorSnapshot CreaSnapshot(params EntitaViewData[] entita)
    {
        return new EditorSnapshot(
            entita,
            new[] { new LayerViewData("Principale", true, null) },
            "Principale",
            null);
    }

    private static EditorSnapshot CreaSnapshotSelezionata(
        int? idEntitaSelezionata,
        params EntitaViewData[] entita)
    {
        return new EditorSnapshot(
            entita,
            new[] { new LayerViewData("Principale", true, null) },
            "Principale",
            idEntitaSelezionata);
    }

    private static PosizionePuntatore CreaPosizione(Point schermo)
    {
        return new PosizionePuntatore(schermo, new CoordinateMondo(0, 0));
    }

    private static PosizionePuntatore CreaPosizioneMondo(double x, double y)
    {
        return new PosizionePuntatore(new Point(0, 0), new CoordinateMondo(x, y));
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

    private sealed class FakeController : IEditorController
    {
        private readonly EditorSnapshot snapshot;

        public FakeController(EditorSnapshot snapshot)
        {
            this.snapshot = snapshot;
        }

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

        public int GetSnapshotCalls { get; private set; }

        public bool EsitoSelezionaPerId { get; set; } = true;

        public List<int?> ChiamateSelezionaPerId { get; } = new();

        public EditorSnapshot GetSnapshot()
        {
            GetSnapshotCalls++;
            return snapshot;
        }

        public bool SelezionaPerId(int? idEntita)
        {
            ChiamateSelezionaPerId.Add(idEntita);
            return EsitoSelezionaPerId;
        }

        public bool CreaPunto(Coordinate2D posizione) => throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) =>
            throw new NotSupportedException();

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool SpostaSelezionata(double deltaX, double deltaY) =>
            throw new NotSupportedException();

        public bool EliminaSelezionata() => throw new NotSupportedException();

        public bool CreaLayer(string nome) => throw new NotSupportedException();

        public bool ImpostaLayerCorrentePerNome(string nomeLayer) =>
            throw new NotSupportedException();

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile) =>
            throw new NotSupportedException();

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb) =>
            throw new NotSupportedException();

        public bool AssegnaSelezionataAlLayerCorrente() =>
            throw new NotSupportedException();
    }

    private sealed class FakeMoveController : IEditorController
    {
        public FakeMoveController(EditorSnapshot snapshot)
        {
            Snapshot = snapshot;
        }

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

        public EditorSnapshot Snapshot { get; set; }

        public bool EsitoSposta { get; set; } = true;

        public Exception? EccezioneSposta { get; set; }

        public List<(double DeltaX, double DeltaY)> ChiamateSposta { get; } = new();

        public EditorSnapshot GetSnapshot() => Snapshot;

        public bool SpostaSelezionata(double deltaX, double deltaY)
        {
            ChiamateSposta.Add((deltaX, deltaY));
            if (EccezioneSposta is not null)
            {
                throw EccezioneSposta;
            }

            return EsitoSposta;
        }

        public bool SelezionaPerId(int? idEntita) => throw new NotSupportedException();

        public bool CreaPunto(Coordinate2D posizione) => throw new NotSupportedException();

        public bool CreaLinea(Coordinate2D inizio, Coordinate2D fine) =>
            throw new NotSupportedException();

        public bool CreaTriangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaRettangolo(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool CreaQuadrato(IReadOnlyList<Coordinate2D> vertici) =>
            throw new NotSupportedException();

        public bool EliminaSelezionata() => throw new NotSupportedException();

        public bool CreaLayer(string nome) => throw new NotSupportedException();

        public bool ImpostaLayerCorrentePerNome(string nomeLayer) =>
            throw new NotSupportedException();

        public bool ImpostaVisibilitaLayer(string nomeLayer, bool visibile) =>
            throw new NotSupportedException();

        public bool ImpostaColoreLayer(string nomeLayer, int? coloreArgb) =>
            throw new NotSupportedException();

        public bool AssegnaSelezionataAlLayerCorrente() =>
            throw new NotSupportedException();
    }
}
