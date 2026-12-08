using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Simulation;

/// <summary>
/// Стратегия вычисления значения вентиля (паттерн Strategy).
/// Позволяет добавлять новые типы вентилей без изменения движка симуляции.
/// </summary>
public interface IGateStrategy
{
    /// <summary>
    /// Возвращает значение выхода или null (undefined), если входные данные неполны.
    /// </summary>
    bool? Evaluate(IReadOnlyList<bool?> inputs);
}

/// <summary>Базовая стратегия для двухвходовых вентилей.</summary>
public abstract class BinaryGateStrategy : IGateStrategy
{
    public bool? Evaluate(IReadOnlyList<bool?> inputs)
    {
        if (inputs.Count != 2 || inputs[0] is null || inputs[1] is null)
        {
            return null;
        }

        return EvaluateBinary(inputs[0]!.Value, inputs[1]!.Value);
    }

    protected abstract bool EvaluateBinary(bool left, bool right);
}

public sealed class AndGateStrategy : BinaryGateStrategy
{
    protected override bool EvaluateBinary(bool left, bool right) => left && right;
}

public sealed class OrGateStrategy : BinaryGateStrategy
{
    protected override bool EvaluateBinary(bool left, bool right) => left || right;
}

public sealed class XorGateStrategy : BinaryGateStrategy
{
    protected override bool EvaluateBinary(bool left, bool right) => left ^ right;
}

public sealed class NandGateStrategy : BinaryGateStrategy
{
    protected override bool EvaluateBinary(bool left, bool right) => !(left && right);
}

public sealed class NorGateStrategy : BinaryGateStrategy
{
    protected override bool EvaluateBinary(bool left, bool right) => !(left || right);
}

public sealed class NotGateStrategy : IGateStrategy
{
    public bool? Evaluate(IReadOnlyList<bool?> inputs)
    {
        if (inputs.Count != 1 || inputs[0] is null)
        {
            return null;
        }

        return !inputs[0]!.Value;
    }
}

/// <summary>
/// Реестр стратегий вентилей. Сопоставляет тип элемента с реализацией.
/// </summary>
public sealed class GateStrategyRegistry
{
    private readonly Dictionary<GateType, IGateStrategy> _strategies = new()
    {
        [GateType.And] = new AndGateStrategy(),
        [GateType.Or] = new OrGateStrategy(),
        [GateType.Not] = new NotGateStrategy(),
        [GateType.Xor] = new XorGateStrategy(),
        [GateType.Nand] = new NandGateStrategy(),
        [GateType.Nor] = new NorGateStrategy()
    };

    public bool? Evaluate(GateType type, IReadOnlyList<bool?> inputs)
    {
        if (!_strategies.TryGetValue(type, out var strategy))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Для этого типа элемента нет стратегии вычисления.");
        }

        return strategy.Evaluate(inputs);
    }
}
