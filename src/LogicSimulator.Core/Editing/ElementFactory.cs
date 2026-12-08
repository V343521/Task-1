using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Editing;

/// <summary>
/// Фабрика элементов (паттерн Factory Method).
/// Создаёт модель элемента и подбирает уникальное понятное имя.
/// </summary>
public sealed class ElementFactory
{
    /// <summary>Создаёт элемент и добавляет его в схему.</summary>
    public CircuitElement Create(Circuit circuit, GateType type, double x, double y, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var element = new CircuitElement
        {
            Id = circuit.NextElementId(),
            Type = type,
            X = x,
            Y = y,
            Name = string.IsNullOrWhiteSpace(name) ? GenerateName(circuit, type) : name.Trim()
        };

        circuit.Elements.Add(element);
        return element;
    }

    /// <summary>Подбирает имя, не конфликтующее с уже существующими элементами.</summary>
    public string GenerateName(Circuit circuit, GateType type)
    {
        var existing = circuit.Elements
            .Select(e => e.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (type == GateType.Input)
        {
            for (var i = 0; i < 26; i++)
            {
                var candidate = ((char)('A' + i)).ToString();
                if (!existing.Contains(candidate))
                {
                    return candidate;
                }
            }

            return Unique($"IN", existing);
        }

        if (type == GateType.Output)
        {
            return Unique("OUT", existing);
        }

        return Unique(type.ShortLabel(), existing);
    }

    private static string Unique(string prefix, IReadOnlySet<string> existing)
    {
        for (var i = 1; i < 1000; i++)
        {
            var candidate = $"{prefix}{i}";
            if (!existing.Contains(candidate))
            {
                return candidate;
            }
        }

        return $"{prefix}_{Guid.NewGuid():N}";
    }
}
