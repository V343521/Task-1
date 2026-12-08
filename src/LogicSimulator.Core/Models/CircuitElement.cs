namespace LogicSimulator.Core.Models;

/// <summary>
/// Элемент схемы. Комбинационная схема не хранит задержек и состояний,
/// кроме значения входного переключателя.
/// </summary>
public sealed class CircuitElement
{
    public int Id { get; init; }

    public GateType Type { get; init; }

    /// <summary>Отображаемое имя элемента (A, B, XOR1, SUM...).</summary>
    public string Name { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    /// <summary>Значение входа (используется только для <see cref="GateType.Input"/>).</summary>
    public bool State { get; set; }

    public int InputCount => Type.InputCount();

    public bool HasOutput => Type.HasOutput();

    public CircuitElement Clone() => new()
    {
        Id = Id,
        Type = Type,
        Name = Name,
        X = X,
        Y = Y,
        State = State
    };
}
