using LogicSimulator.Models;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace LogicSimulator.ViewModels
{
    public class ElementViewModel : INotifyPropertyChanged
    {
        private double _x;
        private double _y;
        private bool _state;
        private bool? _outputValue;

        public int Id { get; set; }
        public GateType Type { get; set; }
        public event Action PositionChanged;

        public double X { get => _x; set { _x = value; OnPropertyChanged(); PositionChanged?.Invoke(); } }
        public double Y { get => _y; set { _y = value; OnPropertyChanged(); PositionChanged?.Invoke(); } }
        public bool State { get => _state; set { _state = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayText)); OnPropertyChanged(nameof(BackgroundColor)); } }

        public bool? OutputValue
        {
            get => _outputValue;
            set { _outputValue = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayText)); OnPropertyChanged(nameof(BackgroundColor)); }
        }

        public string Label => Type switch
        {
            GateType.And => "AND",
            GateType.Or => "OR",
            GateType.Not => "NOT",
            GateType.Xor => "XOR",
            GateType.Nand => "NAND",
            GateType.Nor => "NOR",
            GateType.Input => "IN",
            GateType.Output => "OUT",
            _ => "?"
        };

        // Для отображения состояния (F03)
        public string DisplayText
        {
            get
            {
                if (Type == GateType.Input || Type == GateType.Output) return $"{Label}\n{(State ? "1" : "0")}";
                return $"{Label}\n{(OutputValue.HasValue ? (OutputValue.Value ? "1" : "0") : "X")}";
            }
        }

        // Цвет элемента: Зеленый (1), Красный (0), Серый (X)
        public string BackgroundColor
        {
            get
            {
                if (Type == GateType.Input) return State ? "#2E7D32" : "#C62828";
                if (!OutputValue.HasValue) return "#3E3E42"; // Серый
                return OutputValue.Value ? "#2E7D32" : "#C62828";
            }
        }

        public double InputX => X;
        public double InputY => Y + 25;
        public double OutputX => X + 70;
        public double OutputY => Y + 25;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}