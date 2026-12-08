using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using LogicSimulator.Core.TruthTables;
using LogicSimulator.ViewModels;

namespace LogicSimulator.Views;

public partial class TruthTableWindow : Window
{
    public TruthTableWindow(TruthTable table)
    {
        InitializeComponent();

        var columns = table.InputNames
            .Select(name => (Name: name, IsInput: true))
            .Concat(table.OutputNames.Select(name => (Name: name, IsInput: false)))
            .ToList();

        for (var index = 0; index < columns.Count; index++)
        {
            var column = new DataGridTextColumn
            {
                Header = columns[index].IsInput
                    ? $"{columns[index].Name} (вход)"
                    : $"{columns[index].Name} (выход)",
                Binding = new Binding($"[{index}]"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 70,
                ElementStyle = columns[index].IsInput ? null : OutputCellStyle()
            };

            TableGrid.Columns.Add(column);
        }

        TableGrid.ItemsSource = table.Rows
            .Select(row => new TruthTableRowViewModel(
                row.AllValues.Select(FormatSignal).ToList()))
            .ToList();

        SubtitleText.Text =
            $"Входов: {table.InputNames.Count} • Выходов: {table.OutputNames.Count} • Строк: {table.Rows.Count}";

        RowCountText.Text =
            $"Комбинаций: {table.Rows.Count}. Значения: 1 — истина, 0 — ложь, X — undefined.";

        if (table.Warnings.Count > 0)
        {
            WarningPanel.Visibility = Visibility.Visible;
            WarningText.Text = string.Join("\n", table.Warnings);
        }
    }

    private static string FormatSignal(bool? value) => value switch
    {
        true => "1",
        false => "0",
        _ => "X"
    };

    private static Style OutputCellStyle()
    {
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.ForegroundProperty,
            new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07))));
        style.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Bold));
        return style;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
