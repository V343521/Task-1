namespace LogicSimulator.Core.Models;

/// <summary>
/// Комбинационная схема: набор элементов и связей между их портами.
/// Максимальное количество элементов ограничено техническим заданием (100).
/// </summary>
public sealed class Circuit
{
    public const int MaxElements = 100;

    public string Name { get; set; } = "Без имени";

    public List<CircuitElement> Elements { get; } = new();

    public List<CircuitConnection> Connections { get; } = new();

    public CircuitElement? Find(int id) => Elements.FirstOrDefault(e => e.Id == id);

    public int NextElementId() => Elements.Count == 0 ? 1 : Elements.Max(e => e.Id) + 1;

    /// <summary>Глубокая копия схемы (используется таблицей истинности).</summary>
    public Circuit Clone()
    {
        var copy = new Circuit { Name = Name };
        copy.Elements.AddRange(Elements.Select(e => e.Clone()));
        copy.Connections.AddRange(Connections.Select(c => c.Clone()));
        return copy;
    }

    /// <summary>Удаляет элемент и все инцидентные ему связи.</summary>
    public bool RemoveElement(int elementId)
    {
        var element = Find(elementId);
        if (element is null)
        {
            return false;
        }

        Elements.Remove(element);
        Connections.RemoveAll(c => c.SourceId == elementId || c.TargetId == elementId);
        return true;
    }

    /// <summary>Связь, подключённая к указанному входному порту, либо null.</summary>
    public CircuitConnection? DriverOf(int targetId, int targetPort) =>
        Connections.FirstOrDefault(c => c.TargetId == targetId && c.TargetPort == targetPort);

    public IEnumerable<CircuitConnection> ConnectionsOf(int elementId) =>
        Connections.Where(c => c.SourceId == elementId || c.TargetId == elementId);
}
