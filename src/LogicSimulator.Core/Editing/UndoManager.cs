using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Editing;

/// <summary>Снимок схемы и описание действия, которое к нему привело.</summary>
public sealed class CircuitSnapshot
{
    public CircuitSnapshot(string description, Circuit circuit)
    {
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Circuit = circuit ?? throw new ArgumentNullException(nameof(circuit));
    }

    public string Description { get; }

    public Circuit Circuit { get; }
}

/// <summary>
/// История изменений схемы для отмены/повтора (механика Ctrl+Z / Ctrl+Y).
/// Хранит глубокие копии состояния до каждого изменения, поэтому отмена
/// корректно возвращает удалённые элементы, связи, координаты и состояния входов.
/// </summary>
public sealed class UndoManager
{
    private readonly List<CircuitSnapshot> _undo = new();
    private readonly List<CircuitSnapshot> _redo = new();

    public UndoManager(int capacity = 100)
    {
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Ёмкость истории должна быть положительной.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public int UndoCount => _undo.Count;

    public int RedoCount => _redo.Count;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public string? UndoDescription => _undo.Count > 0 ? _undo[^1].Description : null;

    public string? RedoDescription => _redo.Count > 0 ? _redo[^1].Description : null;

    /// <summary>Сохраняет копию текущего состояния перед изменением.</summary>
    public void Push(string description, Circuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        PushSnapshot(description, circuit.Clone());
    }

    /// <summary>
    /// Сохраняет уже подготовленный снимок. Вызывающий передаёт владение снимком;
    /// повторно клонировать его не нужно.
    /// </summary>
    public void PushSnapshot(string description, Circuit snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        _undo.Add(new CircuitSnapshot(description, snapshot));

        if (_undo.Count > Capacity)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
    }

    /// <summary>
    /// Отменяет последнее изменение. Возвращает снимок, который нужно восстановить,
    /// либо null, если история пуста.
    /// </summary>
    public CircuitSnapshot? Undo(Circuit current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (_undo.Count == 0)
        {
            return null;
        }

        var entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);

        // Текущее состояние пригодится для повтора.
        _redo.Add(new CircuitSnapshot(entry.Description, current.Clone()));
        return entry;
    }

    /// <summary>Повторяет отменённое изменение либо возвращает null.</summary>
    public CircuitSnapshot? Redo(Circuit current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (_redo.Count == 0)
        {
            return null;
        }

        var entry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);

        _undo.Add(new CircuitSnapshot(entry.Description, current.Clone()));
        return entry;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
