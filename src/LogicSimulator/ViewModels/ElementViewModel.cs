using System.Windows;
using LogicSimulator.Controls;
using LogicSimulator.Core.Models;
using LogicSimulator.Infrastructure;

namespace LogicSimulator.ViewModels;

/// <summary>
/// ViewModel элемента схемы. Хранит ссылку на доменную модель,
/// поэтому координаты и состояние входа сразу попадают в сохраняемую схему.
/// </summary>
public sealed class ElementViewModel : ObservableObject
{
    public const double ElementWidth = 70;
    public const double ElementHeight = 50;
    private const double PortSize = 8;

    private readonly CircuitElement _element;
    private bool? _value;

    public ElementViewModel(CircuitElement element)
    {
        _element = element ?? throw new ArgumentNullException(nameof(element));

        var ports = new List<PortViewModel>();
        var inputCount = element.InputCount;
        for (var index = 0; index < inputCount; index++)
        {
            var centerY = InputPortCenterY(inputCount, index);
            ports.Add(new PortViewModel(
                element.Id,
                index,
                isOutput: false,
                left: 0,
                top: centerY - PortSize / 2,
                tooltip: $"Вход №{index + 1}"));
        }

        InputPorts = ports;

        if (element.HasOutput)
        {
            OutputPort = new PortViewModel(
                element.Id,
                0,
                isOutput: true,
                left: ElementWidth - PortSize,
                top: ElementHeight / 2 - PortSize / 2,
                tooltip: "Выход (потяните к входу приёмника)");
        }
    }

    public CircuitElement Model => _element;

    public int Id => _element.Id;

    public GateType Type => _element.Type;

    public bool HasOutput => _element.HasOutput;

    public string Name
    {
        get => _element.Name;
        set
        {
            if (string.Equals(_element.Name, value, StringComparison.Ordinal))
            {
                return;
            }

            _element.Name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(DisplayText));
        }
    }

    public double X
    {
        get => _element.X;
        set
        {
            if (Math.Abs(_element.X - value) < 0.01)
            {
                return;
            }

            _element.X = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OutputX));
            PositionChanged?.Invoke();
        }
    }

    public double Y
    {
        get => _element.Y;
        set
        {
            if (Math.Abs(_element.Y - value) < 0.01)
            {
                return;
            }

            _element.Y = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OutputY));
            PositionChanged?.Invoke();
        }
    }

    public bool State
    {
        get => _element.State;
        set
        {
            if (_element.State == value)
            {
                return;
            }

            _element.State = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SignalText));
            OnPropertyChanged(nameof(DisplayText));
            OnPropertyChanged(nameof(BackgroundColor));
        }
    }

    /// <summary>Рассчитанное значение выхода (null — undefined/X).</summary>
    public bool? Value
    {
        get => _value;
        set
        {
            if (_value == value)
            {
                return;
            }

            _value = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SignalText));
            OnPropertyChanged(nameof(DisplayText));
            OnPropertyChanged(nameof(BackgroundColor));
        }
    }

    public string SignalText => (Type == GateType.Input ? State : Value) switch
    {
        true => "1",
        false => "0",
        _ => "X"
    };

    public string DisplayText => $"{DisplayName}\n{SignalText}";

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name) ? Type.ShortLabel() : Name;

    public string BackgroundColor
    {
        get
        {
            if (Type == GateType.Input)
            {
                return State ? "#2E7D32" : "#C62828";
            }

            return Value switch
            {
                true => "#2E7D32",
                false => "#C62828",
                _ => "#3E3E42"
            };
        }
    }

    public string TypeDescription => Type.DisplayName();

    /// <summary>Акцентный цвет портов, совпадающий с цветом символа элемента.</summary>
    public string PortColor => GateVisualStyle.AccentHex(Type);

    public Visibility OutputPortVisibility => HasOutput ? Visibility.Visible : Visibility.Collapsed;

    public double OutputX => X + ElementWidth - 4;

    public double OutputY => Y + ElementHeight / 2;

    public IReadOnlyList<PortViewModel> InputPorts { get; }

    public PortViewModel? OutputPort { get; }

    public event Action? PositionChanged;

    public double GetInputPortCenterY(int portIndex)
    {
        var inputCount = Type.InputCount();
        if (inputCount <= 0)
        {
            return Y + ElementHeight / 2;
        }

        return Y + InputPortCenterY(inputCount, Math.Clamp(portIndex, 0, inputCount - 1));
    }

    private static double InputPortCenterY(int inputCount, int index)
    {
        if (inputCount <= 1)
        {
            return ElementHeight / 2;
        }

        return index == 0 ? ElementHeight * 0.32 : ElementHeight * 0.68;
    }
}
