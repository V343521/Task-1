using LogicSimulator.Core.Models;

namespace LogicSimulator.Core.Demos;

/// <summary>
/// Готовые демонстрационные схемы. Полусумматор — обязательная демонстрация
/// из технического задания: XOR даёт сумму, AND — перенос.
/// </summary>
public static class DemoCircuits
{
    public static Circuit CreateHalfAdder()
    {
        var circuit = new Circuit { Name = "Полусумматор" };

        var a = Add(circuit, GateType.Input, 60, 100, "A");
        var b = Add(circuit, GateType.Input, 60, 240, "B");
        var xor = Add(circuit, GateType.Xor, 260, 100, "XOR1");
        var and = Add(circuit, GateType.And, 260, 240, "AND1");
        var sum = Add(circuit, GateType.Output, 480, 100, "SUM");
        var carry = Add(circuit, GateType.Output, 480, 240, "CARRY");

        Connect(circuit, a, xor, 0);
        Connect(circuit, b, xor, 1);
        Connect(circuit, a, and, 0);
        Connect(circuit, b, and, 1);
        Connect(circuit, xor, sum, 0);
        Connect(circuit, and, carry, 0);

        return circuit;
    }

    private static CircuitElement Add(Circuit circuit, GateType type, double x, double y, string name)
    {
        var element = new CircuitElement
        {
            Id = circuit.NextElementId(),
            Type = type,
            X = x,
            Y = y,
            Name = name
        };

        circuit.Elements.Add(element);
        return element;
    }

    private static void Connect(Circuit circuit, CircuitElement source, CircuitElement target, int port) =>
        circuit.Connections.Add(new CircuitConnection
        {
            SourceId = source.Id,
            TargetId = target.Id,
            TargetPort = port
        });
}
