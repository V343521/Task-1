using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LogicSimulator.ViewModels
{
    public class ConnectionViewModel : INotifyPropertyChanged
    {
        private double _x1, _y1, _x2, _y2;

        public int SourceId { get; set; }
        public int TargetId { get; set; }

        public double X1 { get => _x1; set { _x1 = value; OnPropertyChanged(); } }
        public double Y1 { get => _y1; set { _y1 = value; OnPropertyChanged(); } }
        public double X2 { get => _x2; set { _x2 = value; OnPropertyChanged(); } }
        public double Y2 { get => _y2; set { _y2 = value; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

