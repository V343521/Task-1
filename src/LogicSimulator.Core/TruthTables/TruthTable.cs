namespace LogicSimulator.Core.TruthTables;

/// <summary>Строка таблицы истинности: значения входов и выходов для одной комбинации.</summary>
public sealed class TruthTableRow
{
    public TruthTableRow(IReadOnlyList<bool?> inputs, IReadOnlyList<bool?> outputs)
    {
        Inputs = inputs;
        Outputs = outputs;
    }

    public IReadOnlyList<bool?> Inputs { get; }

    public IReadOnlyList<bool?> Outputs { get; }

    public IReadOnlyList<bool?> AllValues => Inputs.Concat(Outputs).ToList();
}

/// <summary>Готовая таблица истинности схемы.</summary>
public sealed class TruthTable
{
    public TruthTable(
        IReadOnlyList<string> inputNames,
        IReadOnlyList<string> outputNames,
        IReadOnlyList<TruthTableRow> rows,
        IReadOnlyList<string> warnings)
    {
        InputNames = inputNames;
        OutputNames = outputNames;
        Rows = rows;
        Warnings = warnings;
    }

    public IReadOnlyList<string> InputNames { get; }

    public IReadOnlyList<string> OutputNames { get; }

    public IReadOnlyList<TruthTableRow> Rows { get; }

    /// <summary>Проблемы схемы (циклы, неподключённые входы) на момент расчёта.</summary>
    public IReadOnlyList<string> Warnings { get; }
}

/// <summary>Превышен лимит входов для таблицы истинности.</summary>
public sealed class TruthTableLimitException : Exception
{
    public TruthTableLimitException(int inputCount)
        : base($"Таблица истинности поддерживает не более {TruthTableBuilder.MaxInputs} входов, " +
               $"а в схеме их {inputCount}.")
    {
        InputCount = inputCount;
    }

    public int InputCount { get; }
}
