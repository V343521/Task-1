namespace LogicSimulator.Data.Repositories;

/// <summary>Краткая информация о сохранённой схеме для списка открытия.</summary>
public sealed record CircuitSummary(int Id, string Name, DateTime UpdatedAtUtc, int ElementCount)
{
    public override string ToString() => Name;
}
