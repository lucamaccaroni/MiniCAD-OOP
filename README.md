# MiniCAD-OOP

Piccolo CAD 2D scritto in C#, progetto per l'esame di Programmazione e Modellazione a Oggetti
(Università di Urbino, a.a. 2025/2026).

## Funzionalità

- Disegno di punti, linee, triangoli, rettangoli e quadrati
- Selezione, spostamento ed eliminazione di un'entità
- Layer: creazione, scelta del layer corrente, visibilità, colore e assegnazione dell'entità selezionata

## Requisiti

- .NET SDK 10
- Windows (l'interfaccia grafica usa Windows Forms)

## Avvio

Dalla cartella principale del progetto:

```
dotnet run --project MiniCAD-OOP.WinForms
```

È disponibile anche una dimostrazione da console del modello:

```
dotnet run --project MiniCAD-OOP.csproj
```

## Uso

| Strumento | Come si usa |
|---|---|
| Punto | un clic |
| Linea | due clic sugli estremi |
| Triangolo | tre clic sui vertici |
| Rettangolo | due clic su angoli opposti |
| Quadrato | due clic su vertici opposti |
| Selezione | clic su un'entità |
| Sposta | trascinare e rilasciare, dopo aver selezionato un'entità |

`Esc` annulla l'operazione in corso, `Canc` elimina l'entità selezionata.

## Test

```
dotnet test MiniCAD-OOP.Core.Tests
dotnet test MiniCAD-OOP.WinForms.Tests
```

## Struttura

| Cartella | Contenuto |
|---|---|
| `Models` | entità geometriche, layer e colori (Model) |
| `Services` | `DocumentoCAD` (Model), `EditorController` (Controller) e contratti verso la vista |
| `MiniCAD-OOP.WinForms` | finestra, area di disegno, barra dei layer e strumenti (View) |
| `Core` | file di progetto della libreria che compila `Models` e `Services` |
| `MiniCAD-OOP.Core.Tests`, `MiniCAD-OOP.WinForms.Tests` | test automatici xUnit |
| `UML` | diagrammi PlantUML e relative immagini |
