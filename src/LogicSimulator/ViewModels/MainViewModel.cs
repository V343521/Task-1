using System.Collections.ObjectModel;
using System.Windows.Input;
using LogicSimulator.Core.Demos;
using LogicSimulator.Core.Editing;
using LogicSimulator.Core.Models;
using LogicSimulator.Core.Simulation;
using LogicSimulator.Core.TruthTables;
using LogicSimulator.Core.Validation;
using LogicSimulator.Data.Repositories;
using LogicSimulator.Infrastructure;
using LogicSimulator.Services;

namespace LogicSimulator.ViewModels;

/// <summary>
/// Главная ViewModel приложения. Отвечает за редактирование, симуляцию,
/// валидацию, таблицу истинности и сохранение схем.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly Circuit _circuit = new();
    private readonly SimulationEngine _engine;
    private readonly TruthTableBuilder _truthTableBuilder;
    private readonly CircuitEditor _editor;
    private readonly ICircuitRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly UndoManager _undoManager = new(capacity: 100);

    private string _statusMessage = "Готово.";
    private string _simulationSummary = "В схеме нет индикаторов.";
    private bool _isBusy;
    private bool _hasIssues;
    private SimulationResult? _lastResult;
    private Circuit? _pendingMoveSnapshot;
    private string _pendingMoveDescription = string.Empty;

    public MainViewModel(
        SimulationEngine engine,
        TruthTableBuilder truthTableBuilder,
        CircuitEditor editor,
        ICircuitRepository repository,
        IDialogService dialogs)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _truthTableBuilder = truthTableBuilder ?? throw new ArgumentNullException(nameof(truthTableBuilder));
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

        AddElementCommand = new RelayCommand(
            parameter => AddElement(parameter),
            _ => !IsBusy);

        DeleteElementCommand = new RelayCommand(
            parameter => DeleteElement(parameter as ElementViewModel),
            _ => !IsBusy);

        LoadHalfAdderCommand = new RelayCommand(
            _ => LoadHalfAdder(),
            _ => !IsBusy);

        NewCircuitCommand = new RelayCommand(
            _ => NewCircuit(),
            _ => !IsBusy);

        SaveCircuitCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        OpenCircuitCommand = new AsyncRelayCommand(OpenAsync, () => !IsBusy);
        BuildTruthTableCommand = new AsyncRelayCommand(BuildTruthTableAsync, () => !IsBusy);

        UndoCommand = new RelayCommand(
            _ => Undo(),
            _ => !IsBusy && _undoManager.CanUndo);

        RedoCommand = new RelayCommand(
            _ => Redo(),
            _ => !IsBusy && _undoManager.CanRedo);
    }

    public ObservableCollection<ElementViewModel> Elements { get; } = new();

    public ObservableCollection<ConnectionViewModel> Connections { get; } = new();

    public ObservableCollection<string> ValidationIssues { get; } = new();

    public ICommand AddElementCommand { get; }

    public ICommand DeleteElementCommand { get; }

    public ICommand LoadHalfAdderCommand { get; }

    public ICommand NewCircuitCommand { get; }

    public ICommand SaveCircuitCommand { get; }

    public ICommand OpenCircuitCommand { get; }

    public ICommand BuildTruthTableCommand { get; }

    public ICommand UndoCommand { get; }

    public ICommand RedoCommand { get; }

    public bool CanUndo => _undoManager.CanUndo;

    public bool CanRedo => _undoManager.CanRedo;

    /// <summary>Событие вызывается после полной замены схемы (загрузка/очистка).</summary>
    public event Action? CircuitReloaded;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string SimulationSummary
    {
        get => _simulationSummary;
        private set => SetProperty(ref _simulationSummary, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool HasIssues
    {
        get => _hasIssues;
        private set => SetProperty(ref _hasIssues, value);
    }

    public string CircuitName => _circuit.Name;

    public string ElementCountText =>
        $"Элементов: {Elements.Count} / {Circuit.MaxElements}";

    public string ConnectionCountText => $"Связей: {Connections.Count}";

    public SimulationResult? LastResult => _lastResult;

    /// <summary>Загружает последнюю сохранённую схему или демонстрационный полусумматор.</summary>
    public async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            StatusMessage = "Загрузка сохранённой схемы…";
            var latest = await _repository.GetLatestAsync();

            if (latest is null)
            {
                LoadHalfAdder();
                StatusMessage = "Загружена демонстрационная схема «Полусумматор»: XOR — сумма, AND — перенос.";
            }
            else
            {
                ApplyCircuit(latest);
                StatusMessage = $"Загружена схема «{latest.Name}» из хранилища.";
            }
        }
        catch (Exception ex)
        {
            LoadHalfAdder();
            StatusMessage = $"Хранилище недоступно ({ex.Message}). Загружена демонстрационная схема.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void ReportStatus(string message) => StatusMessage = message;

    public void AddElement(object? parameter)
    {
        if (!TryParseGateType(parameter, out var type))
        {
            StatusMessage = "Неизвестный тип элемента.";
            return;
        }

        var (x, y) = FindFreePosition();
        var snapshot = _circuit.Clone();
        var result = _editor.AddElement(_circuit, type, x, y, out var element);
        if (!result.Success || element is null)
        {
            StatusMessage = result.Message;
            return;
        }

        var viewModel = new ElementViewModel(element);
        AttachElement(viewModel);
        Elements.Add(viewModel);

        RunSimulation();
        CommitUndo("добавление элемента", snapshot);
        ReportEditResult(result.Message);
        RaiseCircuitStats();
    }

    public void DeleteElement(ElementViewModel? element)
    {
        if (element is null)
        {
            return;
        }

        var snapshot = _circuit.Clone();
        var result = _editor.DeleteElement(_circuit, element.Id);
        if (!result.Success)
        {
            StatusMessage = result.Message;
            return;
        }

        foreach (var connection in Connections
                     .Where(c => c.SourceId == element.Id || c.TargetId == element.Id)
                     .ToList())
        {
            Connections.Remove(connection);
        }

        Elements.Remove(element);
        RunSimulation();
        CommitUndo($"удаление «{element.DisplayName}»", snapshot);
        ReportEditResult(result.Message);
        RaiseCircuitStats();
    }

    /// <summary>Создаёт связь с конкретным входным портом.</summary>
    public bool TryAddConnection(int sourceId, int targetId, int targetPort)
    {
        var snapshot = _circuit.Clone();
        var result = _editor.TryConnect(_circuit, sourceId, targetId, targetPort);
        if (!result.Success)
        {
            StatusMessage = result.Message;
            return false;
        }

        var source = Elements.FirstOrDefault(e => e.Id == sourceId);
        var target = Elements.FirstOrDefault(e => e.Id == targetId);
        var model = _circuit.Connections[^1];

        if (source is null || target is null)
        {
            _circuit.Connections.Remove(model);
            StatusMessage = "Не удалось отобразить связь: элемент не найден.";
            return false;
        }

        Connections.Add(new ConnectionViewModel(model, source, target));
        RunSimulation();
        CommitUndo("создание связи", snapshot);
        RaiseCircuitStats();
        ReportEditResult(result.Message);
        return true;
    }

    /// <summary>Быстрая связь: выбирает первый свободный вход приёмника.</summary>
    public bool TryAddConnectionByElements(ElementViewModel? source, ElementViewModel? target)
    {
        if (source is null || target is null)
        {
            return false;
        }

        if (!source.HasOutput)
        {
            StatusMessage = $"Элемент «{source.DisplayName}» не имеет выхода и не может быть источником.";
            return false;
        }

        if (target.Type == GateType.Input)
        {
            StatusMessage = "Вход схемы не имеет входных портов и не может быть приёмником.";
            return false;
        }

        for (var port = 0; port < target.Type.InputCount(); port++)
        {
            if (_circuit.DriverOf(target.Id, port) is null)
            {
                return TryAddConnection(source.Id, target.Id, port);
            }
        }

        StatusMessage = $"Все входы элемента «{target.DisplayName}» уже заняты.";
        return false;
    }

    public void RemoveConnection(ConnectionViewModel? connection)
    {
        if (connection is null)
        {
            return;
        }

        var snapshot = _circuit.Clone();
        var result = _editor.DeleteConnection(_circuit, connection.Model);
        if (!result.Success)
        {
            StatusMessage = result.Message;
            return;
        }

        Connections.Remove(connection);
        RunSimulation();
        CommitUndo("удаление связи", snapshot);
        RaiseCircuitStats();
        ReportEditResult(result.Message);
    }

    public void ToggleInput(ElementViewModel? element)
    {
        if (element is null || element.Type != GateType.Input)
        {
            return;
        }

        var snapshot = _circuit.Clone();
        element.State = !element.State;
        RunSimulation();
        CommitUndo($"переключение входа «{element.DisplayName}»", snapshot);
        ReportEditResult($"Вход «{element.DisplayName}» = {(element.State ? "1" : "0")}.");
    }

    /// <summary>
    /// Переименовывает элемент. Пустое имя возвращает стандартную подпись типа
    /// (AND, XOR, …). Изменение попадает в историю отмены.
    /// </summary>
    public void RenameElement(ElementViewModel? element, string? name)
    {
        if (element is null || IsBusy)
        {
            return;
        }

        var newName = (name ?? string.Empty).Trim();
        if (string.Equals(element.Name, newName, StringComparison.Ordinal))
        {
            return;
        }

        var snapshot = _circuit.Clone();
        var previousName = element.DisplayName;
        element.Name = newName;
        RunSimulation();
        CommitUndo($"переименование «{previousName}»", snapshot);

        ReportEditResult(
            newName.Length == 0
                ? $"Элемент «{previousName}» получил стандартное имя «{element.DisplayName}»."
                : $"Элемент «{previousName}» переименован в «{element.DisplayName}».");
    }

    /// <summary>Запоминает состояние перед началом перетаскивания.</summary>
    public void BeginMoveUndo(ElementViewModel? element)
    {
        if (element is null)
        {
            return;
        }

        _pendingMoveSnapshot = _circuit.Clone();
        _pendingMoveDescription = $"перемещение «{element.DisplayName}»";
    }

    /// <summary>Фиксирует отмену перемещения после первого реального сдвига.</summary>
    public void CommitMoveUndo()
    {
        if (_pendingMoveSnapshot is null)
        {
            return;
        }

        CommitUndo(_pendingMoveDescription, _pendingMoveSnapshot);
        _pendingMoveSnapshot = null;
    }

    /// <summary>Отбрасывает снимок, если элемент не сдвинулся.</summary>
    public void CancelMoveUndo()
    {
        _pendingMoveSnapshot = null;
    }

    private void Undo()
    {
        if (IsBusy)
        {
            return;
        }

        CancelMoveUndo();

        var entry = _undoManager.Undo(_circuit);
        if (entry is null)
        {
            StatusMessage = "Нечего отменять.";
            NotifyHistoryChanged();
            return;
        }

        // Имя схемы не является действием редактирования: сохраняем текущее.
        entry.Circuit.Name = _circuit.Name;
        ApplyCircuit(entry.Circuit, clearHistory: false);
        StatusMessage = $"Отменено: {entry.Description}.";
        NotifyHistoryChanged();
    }

    private void Redo()
    {
        if (IsBusy)
        {
            return;
        }

        CancelMoveUndo();

        var entry = _undoManager.Redo(_circuit);
        if (entry is null)
        {
            StatusMessage = "Нечего повторять.";
            NotifyHistoryChanged();
            return;
        }

        // Имя схемы не является действием редактирования: сохраняем текущее.
        entry.Circuit.Name = _circuit.Name;
        ApplyCircuit(entry.Circuit, clearHistory: false);
        StatusMessage = $"Повторено: {entry.Description}.";
        NotifyHistoryChanged();
    }

    private void CommitUndo(string description, Circuit snapshot)
    {
        _undoManager.PushSnapshot(description, snapshot);
        NotifyHistoryChanged();
    }

    private void NotifyHistoryChanged()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        CommandManager.InvalidateRequerySuggested();
    }

    public void LoadHalfAdder()
    {
        ApplyCircuit(DemoCircuits.CreateHalfAdder());
        StatusMessage = "Загружена демонстрационная схема «Полусумматор»: XOR — сумма, AND — перенос.";
    }

    public void NewCircuit()
    {
        if (Elements.Count > 0 &&
            !_dialogs.Confirm(
                "Новая схема",
                "Очистить текущую схему? Несохранённые изменения будут потеряны."))
        {
            return;
        }

        _editor.Clear(_circuit);
        _circuit.Name = "Без имени";
        Elements.Clear();
        Connections.Clear();
        ValidationIssues.Clear();
        HasIssues = false;
        SimulationSummary = "В схеме нет индикаторов.";
        _undoManager.Clear();
        _pendingMoveSnapshot = null;
        NotifyHistoryChanged();
        RaiseCircuitStats();
        CircuitReloaded?.Invoke();
        StatusMessage = "Создана новая пустая схема.";
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            var summaries = await _repository.GetSummariesAsync();
            var name = _dialogs.RequestCircuitName(
                summaries.Select(s => s.Name).ToList(),
                _circuit.Name);

            if (name is null)
            {
                StatusMessage = "Сохранение отменено.";
                return;
            }

            IsBusy = true;
            StatusMessage = "Сохранение схемы…";
            _circuit.Name = name;
            OnPropertyChanged(nameof(CircuitName));

            await _repository.SaveAsync(_circuit);
            StatusMessage = $"Схема «{name}» сохранена.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Не удалось сохранить схему: {ex.Message}";
            _dialogs.ShowError("Ошибка сохранения", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Загрузка списка сохранённых схем…";
            var summaries = await _repository.GetSummariesAsync();
            IsBusy = false;

            if (summaries.Count == 0)
            {
                StatusMessage = "Нет сохранённых схем.";
                return;
            }

            var selected = _dialogs.SelectCircuitToOpen(summaries);
            if (selected is null)
            {
                StatusMessage = "Открытие отменено.";
                return;
            }

            IsBusy = true;
            StatusMessage = $"Открытие схемы «{selected.Name}»…";
            var circuit = await _repository.GetAsync(selected.Id);
            if (circuit is null)
            {
                StatusMessage = "Схема не найдена — возможно, она была удалена.";
                return;
            }

            ApplyCircuit(circuit);
            StatusMessage = $"Схема «{circuit.Name}» открыта.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Не удалось открыть схему: {ex.Message}";
            _dialogs.ShowError("Ошибка открытия", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task BuildTruthTableAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var inputCount = Elements.Count(e => e.Type == GateType.Input);
        if (inputCount == 0)
        {
            StatusMessage = "Добавьте хотя бы один вход для построения таблицы истинности.";
            return;
        }

        if (inputCount > TruthTableBuilder.MaxInputs)
        {
            var message = $"Таблица истинности строится не более чем для {TruthTableBuilder.MaxInputs} входов, " +
                          $"а в схеме их {inputCount}.";
            StatusMessage = message;
            _dialogs.ShowError("Слишком много входов", message);
            return;
        }

        if (Elements.Count(e => e.Type == GateType.Output) == 0)
        {
            StatusMessage = "Добавьте хотя бы один индикатор (OUT), чтобы увидеть результаты в таблице.";
            return;
        }

        IsBusy = true;
        try
        {
            StatusMessage = "Построение таблицы истинности…";
            var snapshot = _circuit.Clone();
            var table = await Task.Run(() => _truthTableBuilder.Build(snapshot));
            StatusMessage = $"Таблица истинности построена: {table.Rows.Count} строк.";
            _dialogs.ShowTruthTable(table);
        }
        catch (TruthTableLimitException ex)
        {
            StatusMessage = ex.Message;
            _dialogs.ShowError("Таблица истинности", ex.Message);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Не удалось построить таблицу: {ex.Message}";
            _dialogs.ShowError("Ошибка таблицы истинности", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyCircuit(Circuit circuit, bool clearHistory = true)
    {
        _circuit.Elements.Clear();
        _circuit.Connections.Clear();
        Elements.Clear();
        Connections.Clear();
        _circuit.Name = circuit.Name;

        foreach (var element in circuit.Elements)
        {
            _circuit.Elements.Add(element);
            var viewModel = new ElementViewModel(element);
            AttachElement(viewModel);
            Elements.Add(viewModel);
        }

        foreach (var connection in circuit.Connections)
        {
            var source = Elements.FirstOrDefault(e => e.Id == connection.SourceId);
            var target = Elements.FirstOrDefault(e => e.Id == connection.TargetId);
            if (source is null || target is null)
            {
                continue;
            }

            _circuit.Connections.Add(connection);
            Connections.Add(new ConnectionViewModel(connection, source, target));
        }

        RunSimulation();
        RaiseCircuitStats();

        if (clearHistory)
        {
            _undoManager.Clear();
            _pendingMoveSnapshot = null;
            NotifyHistoryChanged();
        }

        CircuitReloaded?.Invoke();
    }

    private void AttachElement(ElementViewModel element)
    {
        element.PositionChanged += () => UpdateConnectionsFor(element);
    }

    private void UpdateConnectionsFor(ElementViewModel element)
    {
        foreach (var connection in Connections
                     .Where(c => c.SourceId == element.Id || c.TargetId == element.Id))
        {
            connection.Refresh();
        }
    }

    private void RunSimulation()
    {
        var result = _engine.Run(_circuit);
        _lastResult = result;

        foreach (var element in Elements)
        {
            element.Value = element.Type == GateType.Input ? element.State : result.ValueOf(element.Id);
        }

        foreach (var connection in Connections)
        {
            connection.Refresh();
        }

        ValidationIssues.Clear();
        foreach (var issue in result.Issues)
        {
            ValidationIssues.Add(issue.Message);
        }

        HasIssues = ValidationIssues.Count > 0;

        var outputs = Elements
            .Where(e => e.Type == GateType.Output)
            .Select(e => $"{e.DisplayName}={e.SignalText}")
            .ToList();

        SimulationSummary = outputs.Count == 0
            ? "В схеме нет индикаторов — добавьте OUT."
            : "Выходы: " + string.Join("   ", outputs);

        StatusMessage = BuildStatus(result);
    }

    private void ReportEditResult(string message)
    {
        // Ошибку цикла нельзя терять за сообщением «связь создана».
        StatusMessage = _lastResult is { HasCycle: true }
            ? $"{message} {BuildStatus(_lastResult)}"
            : message;
    }

    private static string BuildStatus(SimulationResult result)
    {
        if (result.HasCycle)
        {
            var cycle = result.Issues.First(i => i.Kind == ValidationIssueKind.Cycle);
            return $"Ошибка: {cycle.Message}";
        }

        if (result.HasUnconnectedInputs)
        {
            var count = result.Issues.Count(i => i.Kind == ValidationIssueKind.UnconnectedInput);
            return $"Схема рассчитана частично: неподключённых входов — {count}. " +
                   "Значения обозначены X, подробности в панели проверки.";
        }

        if (result.HasIssues)
        {
            return "Схема рассчитана с замечаниями. Подробности в панели проверки.";
        }

        return "Симуляция успешна: значения обновлены.";
    }

    private void RaiseCircuitStats()
    {
        OnPropertyChanged(nameof(CircuitName));
        OnPropertyChanged(nameof(ElementCountText));
        OnPropertyChanged(nameof(ConnectionCountText));
    }

    private (double X, double Y) FindFreePosition()
    {
        const double startX = 15;
        const double startY = 15;
        const double stepX = 78;
        const double stepY = 56;

        for (var row = 0; row < 10; row++)
        {
            for (var column = 0; column < 10; column++)
            {
                var x = startX + column * stepX;
                var y = startY + row * stepY;

                if (_circuit.Elements.All(e =>
                        Math.Abs(e.X - x) > 0.5 || Math.Abs(e.Y - y) > 0.5))
                {
                    return (x, y);
                }
            }
        }

        return (startX, startY);
    }

    private static bool TryParseGateType(object? parameter, out GateType type)
    {
        switch (parameter)
        {
            case GateType gateType:
                type = gateType;
                return true;
            case string text when Enum.TryParse(text, ignoreCase: true, out type) &&
                                  Enum.IsDefined(typeof(GateType), type):
                return true;
            default:
                type = default;
                return false;
        }
    }
}
