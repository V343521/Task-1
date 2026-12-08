namespace LogicSimulator.ViewModels;

/// <summary>Строка для DataGrid таблицы истинности.</summary>
public sealed class TruthTableRowViewModel
{
    public TruthTableRowViewModel(IReadOnlyList<string> cells)
    {
        Cells = cells;
    }

    public IReadOnlyList<string> Cells { get; }

    public string this[int index] => index >= 0 && index < Cells.Count ? Cells[index] : string.Empty;
}
