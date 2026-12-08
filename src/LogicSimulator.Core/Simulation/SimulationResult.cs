using LogicSimulator.Core.Validation;

namespace LogicSimulator.Core.Simulation;

/// <summary>
/// Результат расчёта схемы: значения всех выходов и найденные проблемы.
/// </summary>
public sealed class SimulationResult
{
    public SimulationResult(
        IReadOnlyDictionary<int, bool?> values,
        IReadOnlyList<ValidationIssue> issues)
    {
        Values = values;
        Issues = issues;
    }

    /// <summary>Значение выхода каждого элемента (null — undefined).</summary>
    public IReadOnlyDictionary<int, bool?> Values { get; }

    public IReadOnlyList<ValidationIssue> Issues { get; }

    public bool HasIssues => Issues.Count > 0;

    public bool HasCycle => Issues.Any(i => i.Kind == ValidationIssueKind.Cycle);

    public bool HasUnconnectedInputs => Issues.Any(i => i.Kind == ValidationIssueKind.UnconnectedInput);

    /// <summary>Все ли значения определены.</summary>
    public bool IsFullyDefined => Values.Values.All(v => v.HasValue);

    public bool? ValueOf(int elementId) =>
        Values.TryGetValue(elementId, out var value) ? value : null;
}
