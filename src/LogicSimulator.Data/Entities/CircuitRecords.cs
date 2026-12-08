namespace LogicSimulator.Data.Entities;

/// <summary>Сохранённая схема в базе данных.</summary>
public sealed class CircuitRecord
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public List<ElementRecord> Elements { get; set; } = new();

    public List<ConnectionRecord> Connections { get; set; } = new();
}

/// <summary>Элемент сохранённой схемы.</summary>
public sealed class ElementRecord
{
    public int Id { get; set; }

    public int CircuitId { get; set; }

    /// <summary>Идентификатор элемента внутри схемы.</summary>
    public int ElementId { get; set; }

    public LogicSimulator.Core.Models.GateType Type { get; set; }

    public string Name { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    public bool State { get; set; }
}

/// <summary>Связь сохранённой схемы.</summary>
public sealed class ConnectionRecord
{
    public int Id { get; set; }

    public int CircuitId { get; set; }

    public int SourceElementId { get; set; }

    public int TargetElementId { get; set; }

    public int TargetPort { get; set; }
}
