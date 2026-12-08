namespace LogicSimulator.ViewModels;

/// <summary>Порт элемента для отрисовки и обработки кликов.</summary>
public sealed class PortViewModel
{
    public PortViewModel(
        int ownerId,
        int index,
        bool isOutput,
        double left,
        double top,
        string tooltip)
    {
        OwnerId = ownerId;
        Index = index;
        IsOutput = isOutput;
        Left = left;
        Top = top;
        Tooltip = tooltip;
    }

    public int OwnerId { get; }

    public int Index { get; }

    public bool IsOutput { get; }

    public double Left { get; }

    public double Top { get; }

    public string Tooltip { get; }
}
