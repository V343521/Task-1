using LogicSimulator.Core.Models;
using LogicSimulator.Data.Entities;

namespace LogicSimulator.Data;

/// <summary>Преобразование доменной схемы в сущности БД и обратно.</summary>
public static class CircuitMapper
{
    public static Circuit ToDomain(CircuitRecord record)
    {
        var circuit = new Circuit { Name = record.Name };

        foreach (var element in record.Elements.OrderBy(e => e.Id))
        {
            circuit.Elements.Add(new CircuitElement
            {
                Id = element.ElementId,
                Type = element.Type,
                Name = element.Name,
                X = element.X,
                Y = element.Y,
                State = element.State
            });
        }

        foreach (var connection in record.Connections.OrderBy(c => c.Id))
        {
            circuit.Connections.Add(new CircuitConnection
            {
                SourceId = connection.SourceElementId,
                TargetId = connection.TargetElementId,
                TargetPort = connection.TargetPort
            });
        }

        return circuit;
    }

    public static void Apply(Circuit circuit, CircuitRecord record)
    {
        record.Name = circuit.Name;
        record.Elements.Clear();
        record.Connections.Clear();

        foreach (var element in circuit.Elements)
        {
            record.Elements.Add(new ElementRecord
            {
                ElementId = element.Id,
                Type = element.Type,
                Name = element.Name,
                X = element.X,
                Y = element.Y,
                State = element.State
            });
        }

        foreach (var connection in circuit.Connections)
        {
            record.Connections.Add(new ConnectionRecord
            {
                SourceElementId = connection.SourceId,
                TargetElementId = connection.TargetId,
                TargetPort = connection.TargetPort
            });
        }
    }
}
