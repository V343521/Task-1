using LogicSimulator.Core.Models;
using LogicSimulator.Infrastructure;

namespace LogicSimulator.ViewModels;

/// <summary>
/// ViewModel связи. Геометрия вычисляется из позиций портов,
/// поэтому при перемещении элемента связь остаётся на месте (F01).
/// </summary>
public sealed class ConnectionViewModel : ObservableObject
{
    private readonly ElementViewModel _source;
    private readonly ElementViewModel _target;

    public ConnectionViewModel(
        CircuitConnection connection,
        ElementViewModel source,
        ElementViewModel target)
    {
        Model = connection ?? throw new ArgumentNullException(nameof(connection));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _target = target ?? throw new ArgumentNullException(nameof(target));
    }

    public CircuitConnection Model { get; }

    public int SourceId => Model.SourceId;

    public int TargetId => Model.TargetId;

    public int TargetPort => Model.TargetPort;

    public double X1 => _source.OutputX;

    public double Y1 => _source.OutputY;

    public double X2 => _target.X + 4;

    public double Y2 => _target.GetInputPortCenterY(TargetPort);

    public string StrokeColor => _source.Value switch
    {
        true => "#4CAF50",
        false => "#C62828",
        _ => "#007ACC"
    };

    public string SignalText => _source.Value switch
    {
        true => "1",
        false => "0",
        _ => "X"
    };

    public string Tooltip => $"Сигнал: {SignalText}. ПКМ — удалить связь.";

    /// <summary>Обновляет геометрию и цвет после перемещения или расчёта.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(X1));
        OnPropertyChanged(nameof(Y1));
        OnPropertyChanged(nameof(X2));
        OnPropertyChanged(nameof(Y2));
        OnPropertyChanged(nameof(StrokeColor));
        OnPropertyChanged(nameof(SignalText));
        OnPropertyChanged(nameof(Tooltip));
    }
}
