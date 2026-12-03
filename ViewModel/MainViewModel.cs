using LogicSimulator.Infrastructure;
using LogicSimulator.Models;
using LogicSimulator.Services;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace LogicSimulator.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged // Добавили интерфейс
    {
        private int _nextId = 1;
        private readonly Random _random = new();
        private readonly SimulationEngine _engine = new();
        private string _statusMessage;

        public ObservableCollection<ElementViewModel> Elements { get; } = new();
        public ObservableCollection<ConnectionViewModel> Connections { get; } = new();
        public ICommand AddElementCommand { get; }
        public ICommand DeleteElementCommand { get; }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); }
        }

        public MainViewModel()
        {
            AddElementCommand = new RelayCommand(param =>
            {
                if (param is string typeStr && Enum.TryParse<GateType>(typeStr, out var type))
                {
                    var el = new ElementViewModel
                    {
                        Id = _nextId++,
                        Type = type,
                        X = 100 + _random.Next(0, 200),
                        Y = 100 + _random.Next(0, 200)
                    };
                    el.PositionChanged += () => UpdateConnections(el);
                    el.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(ElementViewModel.State)) Simulate(); };
                    Elements.Add(el);
                    Simulate();
                }
            });

            DeleteElementCommand = new RelayCommand(param =>
            {
                if (param is ElementViewModel element)
                {
                    var toRemove = Connections.Where(c => c.SourceId == element.Id || c.TargetId == element.Id).ToList();
                    foreach (var c in toRemove) Connections.Remove(c);
                    Elements.Remove(element);
                    Simulate();
                }
            });

            var input = new ElementViewModel { Id = _nextId++, Type = GateType.Input, X = 50, Y = 100 };
            var and = new ElementViewModel { Id = _nextId++, Type = GateType.And, X = 250, Y = 100 };
            input.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(ElementViewModel.State)) Simulate(); };

            input.PositionChanged += () => UpdateConnections(input);
            and.PositionChanged += () => UpdateConnections(and);
            Elements.Add(input);
            Elements.Add(and);
        }

        public void TryAddConnection(ElementViewModel source, ElementViewModel target)
        {
            if (source == null || target == null || source == target) return;
            if (source.Type == GateType.Output) return;
            if (target.Type == GateType.Input) return;

            if (Connections.Any(c => c.TargetId == target.Id))
            {
                MessageBox.Show("Этот вход уже занят!");
                return;
            }

            var conn = new ConnectionViewModel { SourceId = source.Id, TargetId = target.Id };
            UpdateConnectionCoords(conn, source, target);
            Connections.Add(conn);
            Simulate();
        }

        public void ToggleInput(ElementViewModel el)
        {
            if (el.Type == GateType.Input)
            {
                el.State = !el.State;
                Simulate();
            }
        }

        private void Simulate()
        {
            _engine.RunSimulation(Elements.ToList(), Connections.ToList());
            StatusMessage = string.IsNullOrEmpty(_engine.ErrorMessage) ? "Симуляция успешна" : _engine.ErrorMessage;
        }

        private void UpdateConnections(ElementViewModel element)
        {
            foreach (var c in Connections.Where(c => c.SourceId == element.Id || c.TargetId == element.Id))
            {
                var src = Elements.FirstOrDefault(e => e.Id == c.SourceId);
                var tgt = Elements.FirstOrDefault(e => e.Id == c.TargetId);
                if (src != null && tgt != null) UpdateConnectionCoords(c, src, tgt);
            }
        }

        private void UpdateConnectionCoords(ConnectionViewModel conn, ElementViewModel src, ElementViewModel tgt)
        {
            conn.X1 = src.OutputX; conn.Y1 = src.OutputY;
            conn.X2 = tgt.InputX; conn.Y2 = tgt.InputY;
        }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}