using System.Windows;
using LogicSimulator.Core.TruthTables;
using LogicSimulator.Data.Repositories;

namespace LogicSimulator.Services;

/// <summary>WPF-реализация диалоговых окон.</summary>
public sealed class DialogService : IDialogService
{
    private static Window? Owner =>
        Application.Current?.MainWindow is { IsLoaded: true } window ? window : null;

    public string? RequestCircuitName(IReadOnlyList<string> existingNames, string suggestedName)
    {
        var window = new Views.SaveCircuitWindow(existingNames, suggestedName);
        if (Owner is { } owner)
        {
            window.Owner = owner;
        }

        return window.ShowDialog() == true ? window.CircuitName : null;
    }

    public CircuitSummary? SelectCircuitToOpen(IReadOnlyList<CircuitSummary> circuits)
    {
        var window = new Views.OpenCircuitWindow(circuits);
        if (Owner is { } owner)
        {
            window.Owner = owner;
        }

        return window.ShowDialog() == true ? window.SelectedCircuit : null;
    }

    public void ShowTruthTable(TruthTable table)
    {
        var window = new Views.TruthTableWindow(table);
        if (Owner is { } owner)
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }

    public bool Confirm(string title, string message)
    {
        var window = new Views.ConfirmWindow(title, message);
        if (Owner is { } owner)
        {
            window.Owner = owner;
        }

        return window.ShowDialog() == true;
    }

    public void ShowError(string title, string message)
    {
        var window = new Views.MessageWindow(title, message);
        if (Owner is { } owner)
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }
}
