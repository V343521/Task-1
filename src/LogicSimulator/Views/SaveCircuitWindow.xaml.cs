using System.Windows;
using System.Windows.Controls;

namespace LogicSimulator.Views;

public partial class SaveCircuitWindow : Window
{
    private readonly HashSet<string> _existingNames;
    private bool _overwriteConfirmed;

    public SaveCircuitWindow(IEnumerable<string> existingNames, string suggestedName)
    {
        InitializeComponent();

        _existingNames = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        ExistingList.ItemsSource = _existingNames
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        NameBox.Text = suggestedName;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string CircuitName => NameBox.Text.Trim();

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _overwriteConfirmed = false;
        WarningText.Visibility = Visibility.Collapsed;
    }

    private void ExistingList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ExistingList.SelectedItem is string name)
        {
            NameBox.Text = name;
            NameBox.CaretIndex = name.Length;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = CircuitName;

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowWarning("Введите имя схемы.");
            return;
        }

        if (_existingNames.Contains(name) && !_overwriteConfirmed)
        {
            _overwriteConfirmed = true;
            ShowWarning("Схема с таким именем уже существует. Нажмите «Сохранить» ещё раз, чтобы перезаписать её.");
            return;
        }

        DialogResult = true;
        Close();
    }

    private void ShowWarning(string message)
    {
        WarningText.Text = message;
        WarningText.Visibility = Visibility.Visible;
    }
}
