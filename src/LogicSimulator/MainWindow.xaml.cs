using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LogicSimulator.Core.Models;
using LogicSimulator.ViewModels;

namespace LogicSimulator;

public partial class MainWindow : Window
{
    private bool _initialized;
    private bool _isDragging;
    private bool _dragMoved;
    private bool _closingNameEditor;
    private Point _dragStart;
    private double _dragOriginX;
    private double _dragOriginY;
    private ElementViewModel? _selected;
    private ElementViewModel? _pendingSource;
    private ElementViewModel? _shiftSource;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += MainWindow_DataContextChanged;
    }

    private MainViewModel? Main => DataContext as MainViewModel;

    private void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldViewModel)
        {
            oldViewModel.CircuitReloaded -= OnCircuitReloaded;
        }

        if (e.NewValue is MainViewModel newViewModel)
        {
            newViewModel.CircuitReloaded += OnCircuitReloaded;
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        if (DataContext is MainViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }

    private void OnCircuitReloaded()
    {
        Main?.CancelMoveUndo();
        Mouse.Capture(null);
        _isDragging = false;
        CancelPending();
        _selected = null;
    }

    private void Element_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not ElementViewModel viewModel ||
            Main is not { } main)
        {
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
        {
            HandleShiftClick(viewModel, main);
            e.Handled = true;
            return;
        }

        if (_pendingSource is not null)
        {
            if (_pendingSource.Id == viewModel.Id)
            {
                main.ReportStatus("Нельзя соединить элемент сам с собой.");
            }
            else
            {
                main.TryAddConnectionByElements(_pendingSource, viewModel);
            }

            CancelPending();
            e.Handled = true;
            return;
        }

        _selected = viewModel;
        _dragStart = e.GetPosition(EditorSurface);
        _dragOriginX = viewModel.X;
        _dragOriginY = viewModel.Y;
        _isDragging = true;
        _dragMoved = false;
        main.BeginMoveUndo(viewModel);
        element.CaptureMouse();
        e.Handled = true;
    }

    private void Element_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging ||
            e.LeftButton != MouseButtonState.Pressed ||
            sender is not FrameworkElement element ||
            element.DataContext is not ElementViewModel viewModel)
        {
            return;
        }

        var position = e.GetPosition(EditorSurface);
        var deltaX = position.X - _dragStart.X;
        var deltaY = position.Y - _dragStart.Y;

        if (!_dragMoved && (Math.Abs(deltaX) > 3 || Math.Abs(deltaY) > 3))
        {
            _dragMoved = true;
            Main?.CommitMoveUndo();
        }

        var maxX = Math.Max(0, EditorSurface.ActualWidth - ElementViewModel.ElementWidth);
        var maxY = Math.Max(0, EditorSurface.ActualHeight - ElementViewModel.ElementHeight);

        viewModel.X = Math.Clamp(_dragOriginX + deltaX, 0, maxX);
        viewModel.Y = Math.Clamp(_dragOriginY + deltaY, 0, maxY);
        e.Handled = true;
    }

    private void Element_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element &&
            element.DataContext is ElementViewModel viewModel)
        {
            element.ReleaseMouseCapture();

            if (_isDragging && !_dragMoved && viewModel.Type == GateType.Input)
            {
                Main?.ToggleInput(viewModel);
            }
        }

        Main?.CancelMoveUndo();
        _isDragging = false;
        e.Handled = true;
    }

    private void Element_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element &&
            element.DataContext is ElementViewModel viewModel)
        {
            if (_pendingSource?.Id == viewModel.Id || _shiftSource?.Id == viewModel.Id)
            {
                CancelPending();
            }

            _selected = null;
            Main?.DeleteElement(viewModel);
            e.Handled = true;
        }
    }

    /// <summary>Клик по имени над элементом открывает inline-редактор подписи.</summary>
    private void ElementName_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement hitArea ||
            hitArea.DataContext is not ElementViewModel viewModel ||
            hitArea.Parent is not Panel nameLayer ||
            nameLayer.Children.OfType<TextBox>().FirstOrDefault() is not { } editor)
        {
            return;
        }

        CancelPending();
        _isDragging = false;
        _selected = null;
        Mouse.Capture(null);

        hitArea.Visibility = Visibility.Collapsed;
        editor.Text = viewModel.Name;
        editor.Visibility = Visibility.Visible;
        editor.Focus();
        editor.SelectAll();
        Keyboard.Focus(editor);

        e.Handled = true;
    }

    private void ElementNameEditor_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox editor)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
                CommitNameEditor(editor);
                e.Handled = true;
                break;

            case Key.Escape:
                CloseNameEditor(editor);
                e.Handled = true;
                break;
        }
    }

    private void ElementNameEditor_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!_closingNameEditor &&
            sender is TextBox { Visibility: Visibility.Visible } editor)
        {
            CommitNameEditor(editor);
        }
    }

    private void CommitNameEditor(TextBox editor)
    {
        var viewModel = editor.DataContext as ElementViewModel;
        var newName = editor.Text;

        CloseNameEditor(editor);

        if (viewModel is not null)
        {
            Main?.RenameElement(viewModel, newName);
        }
    }

    private void CloseNameEditor(TextBox editor)
    {
        _closingNameEditor = true;

        try
        {
            editor.Visibility = Visibility.Collapsed;

            if (editor.Parent is Panel nameLayer &&
                nameLayer.Children.OfType<Border>().FirstOrDefault() is { } hitArea)
            {
                hitArea.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            _closingNameEditor = false;
        }
    }

    private void InputPort_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not PortViewModel port ||
            Main is not { } main)
        {
            return;
        }

        var source = _pendingSource ?? _shiftSource;
        if (source is null)
        {
            main.ReportStatus("Сначала выберите выход источника (синий кружок справа), затем вход приёмника.");
            e.Handled = true;
            return;
        }

        if (source.Id == port.OwnerId)
        {
            main.ReportStatus("Нельзя соединить элемент сам с собой.");
        }
        else
        {
            main.TryAddConnection(source.Id, port.OwnerId, port.Index);
        }

        CancelPending();
        e.Handled = true;
    }

    private void OutputPort_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not ElementViewModel viewModel ||
            !viewModel.HasOutput)
        {
            return;
        }

        CancelPending();
        _pendingSource = viewModel;

        var position = e.GetPosition(EditorSurface);
        PreviewConnection.X1 = viewModel.OutputX;
        PreviewConnection.Y1 = viewModel.OutputY;
        PreviewConnection.X2 = position.X;
        PreviewConnection.Y2 = position.Y;
        PreviewConnection.Visibility = Visibility.Visible;

        Main?.ReportStatus(
            $"Источник «{viewModel.DisplayName}» выбран. Нажмите на вход приёмника; Esc — отмена.");
        e.Handled = true;
    }

    private void EditorSurface_MouseMove(object sender, MouseEventArgs e)
    {
        if (_pendingSource is null)
        {
            return;
        }

        var position = e.GetPosition(EditorSurface);
        PreviewConnection.X2 = position.X;
        PreviewConnection.Y2 = position.Y;
    }

    private void EditorSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_pendingSource is not null)
        {
            CancelPending();
            Main?.ReportStatus("Создание связи отменено.");
        }

        _selected = null;
        e.Handled = true;
    }

    private void EditorSurface_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        CancelPending();
        _selected = null;
        e.Handled = true;
    }

    private void Connection_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element &&
            element.DataContext is ConnectionViewModel connection)
        {
            Main?.RemoveConnection(connection);
            e.Handled = true;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // В режиме редактирования имени Ctrl+Z относится к тексту, а не к схеме.
        if (Keyboard.FocusedElement is TextBox)
        {
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

        if (e.Key == Key.Z)
        {
            if (shift)
            {
                Main?.RedoCommand.Execute(null);
            }
            else
            {
                Main?.UndoCommand.Execute(null);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Y)
        {
            Main?.RedoCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Escape:
                Mouse.Capture(null);
                _isDragging = false;
                _selected = null;
                Main?.CancelMoveUndo();
                CancelPending();
                e.Handled = true;
                break;

            case Key.Delete when _selected is not null:
                Main?.DeleteElement(_selected);
                _selected = null;
                e.Handled = true;
                break;

            case Key.S when (Keyboard.Modifiers & ModifierKeys.Control) != 0:
                if (Main?.SaveCircuitCommand.CanExecute(null) == true)
                {
                    Main.SaveCircuitCommand.Execute(null);
                }

                e.Handled = true;
                break;

            case Key.O when (Keyboard.Modifiers & ModifierKeys.Control) != 0:
                if (Main?.OpenCircuitCommand.CanExecute(null) == true)
                {
                    Main.OpenCircuitCommand.Execute(null);
                }

                e.Handled = true;
                break;

            case Key.T when (Keyboard.Modifiers & ModifierKeys.Control) != 0:
                if (Main?.BuildTruthTableCommand.CanExecute(null) == true)
                {
                    Main.BuildTruthTableCommand.Execute(null);
                }

                e.Handled = true;
                break;
        }
    }

    private void HandleShiftClick(ElementViewModel viewModel, MainViewModel main)
    {
        if (_pendingSource is not null)
        {
            CancelPending();
        }

        if (_shiftSource is null)
        {
            if (!viewModel.HasOutput)
            {
                main.ReportStatus($"Элемент «{viewModel.DisplayName}» не имеет выхода и не может быть источником.");
                return;
            }

            _shiftSource = viewModel;
            main.ReportStatus(
                $"Источник «{viewModel.DisplayName}» выбран. Shift+клик по приёмнику завершит связь.");
            return;
        }

        if (_shiftSource.Id == viewModel.Id)
        {
            _shiftSource = null;
            main.ReportStatus("Выбор источника отменён.");
            return;
        }

        var source = _shiftSource;
        _shiftSource = null;
        main.TryAddConnectionByElements(source, viewModel);
    }

    private void CancelPending()
    {
        _pendingSource = null;
        _shiftSource = null;
        PreviewConnection.Visibility = Visibility.Collapsed;
    }
}
