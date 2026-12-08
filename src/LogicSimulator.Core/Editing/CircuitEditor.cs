using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Editing;

/// <summary>
/// Правила редактирования схемы, отделённые от UI (F01, F02).
/// Гарантирует лимит элементов и корректность связей на уровне модели.
/// </summary>
public sealed class CircuitEditor
{
    private readonly ElementFactory _factory;

    public CircuitEditor(ElementFactory? factory = null)
    {
        _factory = factory ?? new ElementFactory();
    }

    /// <summary>Добавляет элемент, если не достигнут лимит в 100 элементов.</summary>
    public EditResult AddElement(
        Circuit circuit,
        GateType type,
        double x,
        double y,
        out CircuitElement? element,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        element = null;

        if (circuit.Elements.Count >= Circuit.MaxElements)
        {
            return EditResult.Fail(
                $"Достигнут лимит: в схеме не может быть больше {Circuit.MaxElements} элементов.");
        }

        element = _factory.Create(circuit, type, x, y, name);
        return EditResult.Ok($"Добавлен элемент «{element.Name}» ({type.DisplayName()}).");
    }

    /// <summary>Удаляет элемент вместе со всеми его связями.</summary>
    public EditResult DeleteElement(Circuit circuit, int elementId)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var element = circuit.Find(elementId);
        if (element is null)
        {
            return EditResult.Fail("Элемент уже удалён.");
        }

        var removedConnections = circuit.ConnectionsOf(elementId).Count();
        circuit.RemoveElement(elementId);

        return EditResult.Ok(
            removedConnections == 0
                ? $"Элемент «{element.Name}» удалён."
                : $"Элемент «{element.Name}» удалён вместе со связями ({removedConnections}).");
    }

    /// <summary>
    /// Создаёт связь «выход источника → вход приёмника».
    /// Разрешает ветвление выхода, запрещает второй источник на занятом входе.
    /// </summary>
    public EditResult TryConnect(Circuit circuit, int sourceId, int targetId, int targetPort)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var source = circuit.Find(sourceId);
        var target = circuit.Find(targetId);

        if (source is null || target is null)
        {
            return EditResult.Fail("Не удалось найти элемент для создания связи.");
        }

        if (sourceId == targetId)
        {
            return EditResult.Fail("Нельзя соединить элемент сам с собой.");
        }

        if (!source.HasOutput)
        {
            return EditResult.Fail(
                $"Индикатор «{source.Name}» не имеет выхода и не может быть источником сигнала.");
        }

        if (target.Type == GateType.Input)
        {
            return EditResult.Fail("Вход схемы не имеет входных портов и не может быть приёмником.");
        }

        if (targetPort < 0 || targetPort >= target.InputCount)
        {
            return EditResult.Fail(
                $"У элемента «{target.Name}» нет входа №{targetPort + 1}.");
        }

        var existing = circuit.DriverOf(targetId, targetPort);
        if (existing is not null)
        {
            var existingSource = circuit.Find(existing.SourceId);
            var sourceName = existingSource?.Name ?? $"#{existing.SourceId}";
            return EditResult.Fail(
                $"Вход №{targetPort + 1} элемента «{target.Name}» уже занят источником «{sourceName}». " +
                "У одного входа может быть только один источник.");
        }

        circuit.Connections.Add(new CircuitConnection
        {
            SourceId = sourceId,
            TargetId = targetId,
            TargetPort = targetPort
        });

        return EditResult.Ok(
            $"Создана связь: «{source.Name}» → вход №{targetPort + 1} «{target.Name}».");
    }

    /// <summary>Удаляет конкретную связь.</summary>
    public EditResult DeleteConnection(Circuit circuit, CircuitConnection connection)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        ArgumentNullException.ThrowIfNull(connection);

        if (!circuit.Connections.Remove(connection))
        {
            return EditResult.Fail("Связь уже удалена.");
        }

        return EditResult.Ok("Связь удалена.");
    }

    /// <summary>Полностью очищает схему.</summary>
    public void Clear(Circuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        circuit.Elements.Clear();
        circuit.Connections.Clear();
    }
}
