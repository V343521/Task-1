using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using LogicSimulator.Core.Editing;
using LogicSimulator.Core.Simulation;
using LogicSimulator.Core.TruthTables;
using LogicSimulator.Data.Repositories;
using LogicSimulator.Services;
using LogicSimulator.ViewModels;
using LogicSimulator.Views;

namespace LogicSimulator;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LogicSimulator");

        var repository = new CircuitRepository(Path.Combine(dataDirectory, "circuits.db"));
        var dialogService = new DialogService();

        var viewModel = new MainViewModel(
            new SimulationEngine(),
            new TruthTableBuilder(),
            new CircuitEditor(),
            repository,
            dialogService);

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Debug.WriteLine(e.Exception);

        e.Handled = true;
        var window = new MessageWindow("Непредвиденная ошибка", e.Exception.Message);
        if (MainWindow is { IsLoaded: true } owner)
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }
}
