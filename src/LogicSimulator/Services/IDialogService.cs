using LogicSimulator.Core.TruthTables;
using LogicSimulator.Data.Repositories;

namespace LogicSimulator.Services;

/// <summary>
/// Абстракция диалоговых окон, чтобы ViewModel не зависел от WPF-окон напрямую.
/// </summary>
public interface IDialogService
{
    string? RequestCircuitName(IReadOnlyList<string> existingNames, string suggestedName);

    CircuitSummary? SelectCircuitToOpen(IReadOnlyList<CircuitSummary> circuits);

    void ShowTruthTable(TruthTable table);

    bool Confirm(string title, string message);

    void ShowError(string title, string message);
}
