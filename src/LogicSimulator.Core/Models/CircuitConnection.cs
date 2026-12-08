namespace LogicSimulator.Core.Models;

/// <summary>
/// Направленная связь «выход источника → вход приёмника».
/// Один входной порт принимает ровно один источник (F02).
/// </summary>
public sealed class CircuitConnection
{
    public int SourceId { get; init; }

    public int TargetId { get; init; }

    /// <summary>Номер входного порта приёмника, начиная с 0.</summary>
    public int TargetPort { get; init; }

    public CircuitConnection Clone() => new()
    {
        SourceId = SourceId,
        TargetId = TargetId,
        TargetPort = TargetPort
    };
}
