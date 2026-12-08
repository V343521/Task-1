using System.Windows;
using System.Windows.Input;
using LogicSimulator.Data.Repositories;

namespace LogicSimulator.Views;

public partial class OpenCircuitWindow : Window
{
    public OpenCircuitWindow(IReadOnlyList<CircuitSummary> circuits)
    {
        InitializeComponent();

        ExistingList.ItemsSource = circuits
            .Select(summary => new CircuitListItem(summary))
            .ToList();

        Loaded += (_, _) =>
        {
            if (ExistingList.Items.Count > 0)
            {
                ExistingList.SelectedIndex = 0;
            }
        };
    }

    public CircuitSummary? SelectedCircuit =>
        (ExistingList.SelectedItem as CircuitListItem)?.Summary;

    private void ExistingList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        OpenButton.IsEnabled = SelectedCircuit is not null;
    }

    private void ExistingList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedCircuit is not null)
        {
            DialogResult = true;
            Close();
        }
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedCircuit is null)
        {
            return;
        }

        DialogResult = true;
        Close();
    }

    public sealed class CircuitListItem
    {
        public CircuitListItem(CircuitSummary summary)
        {
            Summary = summary;
        }

        public CircuitSummary Summary { get; }

        public string Name => Summary.Name;

        public string Details =>
            $"{Summary.ElementCount} элементов • {Summary.UpdatedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}";
    }
}
