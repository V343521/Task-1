using System.Windows;
using System.Windows.Input;
using LogicSimulator.ViewModels;

namespace LogicSimulator
{
    public partial class MainWindow : Window
    {
        private Point _clickPosition;
        private bool _isDragging;
        private ElementViewModel _connectionSource; // Для создания связей через Shift

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Element_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is ElementViewModel vm)
            {
                // Если зажат Shift — запоминаем элемент для связи
                if (Keyboard.Modifiers == ModifierKeys.Shift)
                {
                    if (_connectionSource == null)
                    {
                        _connectionSource = vm;
                    }
                    else
                    {
                        if (DataContext is MainViewModel mainVm)
                        {
                            mainVm.TryAddConnection(_connectionSource, vm);
                        }
                        _connectionSource = null;
                    }
                    e.Handled = true;
                    return;
                }

                _clickPosition = e.GetPosition(this);
                element.CaptureMouse();
                _isDragging = true;
                e.Handled = true;
            }
        }

        private void Element_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging && e.LeftButton == MouseButtonState.Pressed && sender is FrameworkElement element)
            {
                var currentPosition = e.GetPosition(this);
                var offset = currentPosition - _clickPosition;

                if (element.DataContext is ElementViewModel vm)
                {
                    vm.X += offset.X;
                    vm.Y += offset.Y;
                    _clickPosition = currentPosition;
                }
                e.Handled = true;
            }
        }

        private void Element_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                element.ReleaseMouseCapture();
                _isDragging = false;
                e.Handled = true;
            }
        }

        private void Element_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is ElementViewModel vm)
            {
                if (DataContext is MainViewModel mainVm)
                {
                    mainVm.DeleteElementCommand.Execute(vm);
                }
                e.Handled = true;
            }
        }
    }
}