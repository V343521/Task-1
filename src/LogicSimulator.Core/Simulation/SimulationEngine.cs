using LogicSimulator.Core.Models;
using LogicSimulator.Core.Validation;

namespace LogicSimulator.Core.Simulation;

/// <summary>
/// Движок симуляции комбинационной схемы.
/// Рассчитывает значения рекурсивно с мемоизацией и защитой от циклов,
/// поэтому даже некорректная схема не приводит к зависанию (F03, F04).
/// </summary>
public sealed class SimulationEngine
{
    private readonly CircuitValidator _validator;
    private readonly GateStrategyRegistry _strategies;

    public SimulationEngine()
        : this(new CircuitValidator(), new GateStrategyRegistry())
    {
    }

    public SimulationEngine(CircuitValidator validator, GateStrategyRegistry strategies)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
    }

    public SimulationResult Run(Circuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var issues = _validator.Validate(circuit);
        var byId = circuit.Elements.ToDictionary(e => e.Id);

        // Для расчёта используем первый источник на каждый входной порт.
        var drivers = new Dictionary<(int TargetId, int Port), int>();
        foreach (var connection in circuit.Connections)
        {
            if (!byId.ContainsKey(connection.SourceId) || !byId.ContainsKey(connection.TargetId))
            {
                continue;
            }

            var target = byId[connection.TargetId];
            if (connection.TargetPort < 0 || connection.TargetPort >= target.InputCount)
            {
                continue;
            }

            drivers.TryAdd((connection.TargetId, connection.TargetPort), connection.SourceId);
        }

        var values = new Dictionary<int, bool?>();
        var visiting = new HashSet<int>();
        var evaluated = new HashSet<int>();

        foreach (var element in circuit.Elements)
        {
            Evaluate(element, byId, drivers, values, visiting, evaluated);
        }

        // Гарантируем запись для каждого элемента, даже если он не был достигнут.
        foreach (var element in circuit.Elements)
        {
            values.TryAdd(element.Id, null);
        }

        return new SimulationResult(values, issues);
    }

    private bool? Evaluate(
        CircuitElement element,
        IReadOnlyDictionary<int, CircuitElement> byId,
        IReadOnlyDictionary<(int TargetId, int Port), int> drivers,
        Dictionary<int, bool?> values,
        HashSet<int> visiting,
        HashSet<int> evaluated)
    {
        if (evaluated.Contains(element.Id))
        {
            return values[element.Id];
        }

        // Цикл: не уходим в бесконечную рекурсию, возвращаем undefined.
        if (!visiting.Add(element.Id))
        {
            return null;
        }

        bool? result;

        if (element.Type == GateType.Input)
        {
            result = element.State;
        }
        else if (element.Type == GateType.Output)
        {
            result = drivers.TryGetValue((element.Id, 0), out var sourceId)
                && byId.TryGetValue(sourceId, out var source)
                    ? Evaluate(source, byId, drivers, values, visiting, evaluated)
                    : null;
        }
        else
        {
            var inputs = new List<bool?>(element.InputCount);
            for (var port = 0; port < element.InputCount; port++)
            {
                if (drivers.TryGetValue((element.Id, port), out var sourceId)
                    && byId.TryGetValue(sourceId, out var source))
                {
                    inputs.Add(Evaluate(source, byId, drivers, values, visiting, evaluated));
                }
                else
                {
                    inputs.Add(null);
                }
            }

            // Любой неопределённый вход делает выход неопределённым.
            result = inputs.Any(v => !v.HasValue)
                ? null
                : _strategies.Evaluate(element.Type, inputs);
        }

        visiting.Remove(element.Id);
        evaluated.Add(element.Id);
        values[element.Id] = result;
        return result;
    }
}
