using System.ComponentModel;
using System.Windows;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf;

/// <summary>Modal window to choose what the ESP32 board shows and how it draws the meters (R-029).</summary>
public partial class EspDisplayWindow : Window
{
    private readonly EspDisplayViewModel? _viewModel;

    public EspDisplayWindow()
    {
        InitializeComponent();
        Closing += OnClosing;
    }

    public EspDisplayWindow(EspDisplayViewModel viewModel)
        : this()
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = viewModel;
        viewModel.RequestClose += OnRequestClose;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // Closing is blocked while a save is in flight.
        if (_viewModel is { IsSaving: true })
        {
            e.Cancel = true;
        }
    }

    private void OnRequestClose(bool result)
    {
        try
        {
            DialogResult = result;
        }
        catch (InvalidOperationException)
        {
            // Not shown modally (test hosts): fall through to Close.
        }

        Close();
    }
}
