using LogicSimulator.Core.Models;
using LogicSimulator.Core.Simulation;

namespace LogicSimulator.Core.TruthTables;

/// <summary>
/// Построение таблицы истинности для схемы с не более чем 8 входами (F05).
/// Каждая комбинация рассчитывается на копии схемы, исходная схема не изменяется.
/// </summary>
public sealed class TruthTableBuilder
{
    public const int MaxInputs = 8;

    private readonly SimulationEngine _engine;

    public TruthTableBuilder(SimulationEngine? engine = null)
    {
        _engine = engine ?? new SimulationEngine();
    }

    public TruthTable Build(Circuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var inputs = circuit.Elements
            .Where(e => e.Type == GateType.Input)
            .OrderBy(e => e.X)
            .ThenBy(e => e.Y)
            .ThenBy(e => e.Id)
            .ToList();

        if (inputs.Count > MaxInputs)
        {
            throw new TruthTableLimitException(inputs.Count);
        }

        var outputs = circuit.Elements
            .Where(e => e.Type == GateType.Output)
            .OrderBy(e => e.X)
            .ThenBy(e => e.Y)
            .ThenBy(e => e.Id)
            .ToList();

        var inputNames = inputs.Select(NameOf).ToList();
        var outputNames = outputs.Select(NameOf).ToList();

        var baseline = _engine.Run(circuit);
        var warnings = baseline.Issues
            .Select(i => i.Message)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var rows = new List<TruthTableRow>();
        var combinations = 1 << inputs.Count; // 2^n, для n <= 8 максимум 256

        for (var mask = 0; mask < combinations; mask++)
        {
            var copy = circuit.Clone();

            for (var index = 0; index < inputs.Count; index++)
            {
                // Первый вход — старший бит, чтобы строки шли в привычном порядке 00, 01, 10, 11.
                var bit = (mask >> (inputs.Count - 1 - index)) & 1;
                var copyInput = copy.Find(inputs[index].Id);
                if (copyInput is not null)
                {
                    copyInput.State = bit == 1;
                }
            }

            var result = _engine.Run(copy);

            var rowInputs = inputs
                .Select(input => (bool?)copy.Find(input.Id)?.State)
                .ToList();

            var rowOutputs = outputs
                .Select(output => result.ValueOf(output.Id))
                .ToList();

            rows.Add(new TruthTableRow(rowInputs, rowOutputs));
        }

        return new TruthTable(inputNames, outputNames, rows, warnings);
    }

    private static string NameOf(CircuitElement element) =>
        string.IsNullOrWhiteSpace(element.Name) ? $"#{element.Id}" : element.Name;
}
