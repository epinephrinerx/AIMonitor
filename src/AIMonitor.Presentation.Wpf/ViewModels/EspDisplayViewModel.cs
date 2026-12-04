using System.Windows.Input;
using AIMonitor.Application.Settings;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>
/// View model of the "ESP32 display" window (R-029): which view (quota or service) and style (gauge or bar) the board
/// uses. "" means "keep the board's choice" and is what the window shows until the user picks something. Apply and OK
/// write only these two settings through the <see cref="SettingsSession"/>; Cancel closes without saving.
/// </summary>
public sealed class EspDisplayViewModel : ViewModelBase
{
    private readonly SettingsSession _session;
    private string _view;
    private string _style;
    private string? _saveError;
    private bool _isSaving;

    /// <param name="session">The session the choice is saved into.</param>
    /// <param name="displayEnabled">Whether sending is on, when that differs from the saved setting (the Settings dialog's unsaved checkbox); null reads the session.</param>
    public EspDisplayViewModel(SettingsSession session, bool? displayEnabled = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        var current = session.Current;
        _view = AppSettings.NormalizeEspDisplayView(current.EspDisplayView);
        _style = AppSettings.NormalizeEspDisplayStyle(current.EspDisplayStyle);
        IsDisplayOff = !(displayEnabled ?? current.EspDisplayEnabled);

        ApplyCommand = new RelayCommand(async () => await ApplyAsync(), () => !IsSaving);
        OkCommand = new RelayCommand(async () => await OkAsync(), () => !IsSaving);
        CancelCommand = new RelayCommand(() => RequestClose?.Invoke(false), () => !IsSaving);
    }

    /// <summary>"", "quota" or "service"; anything else is stored as "".</summary>
    public string View
    {
        get => _view;
        set
        {
            var normalized = AppSettings.NormalizeEspDisplayView(value);
            if (SetProperty(ref _view, normalized))
            {
                OnPropertyChanged(nameof(IsViewKeep));
                OnPropertyChanged(nameof(IsViewQuota));
                OnPropertyChanged(nameof(IsViewService));
            }
        }
    }

    /// <summary>"", "gauge" or "bar"; anything else is stored as "".</summary>
    public string Style
    {
        get => _style;
        set
        {
            var normalized = AppSettings.NormalizeEspDisplayStyle(value);
            if (SetProperty(ref _style, normalized))
            {
                OnPropertyChanged(nameof(IsStyleKeep));
                OnPropertyChanged(nameof(IsStyleGauge));
                OnPropertyChanged(nameof(IsStyleBar));
            }
        }
    }

    // One bool per radio button; only the button being checked writes (an unchecked one reports false as its sibling is picked).
    public bool IsViewKeep { get => View.Length == 0; set { if (value) View = ""; } }

    public bool IsViewQuota { get => View == AppSettings.EspDisplayViewQuota; set { if (value) View = AppSettings.EspDisplayViewQuota; } }

    public bool IsViewService { get => View == AppSettings.EspDisplayViewService; set { if (value) View = AppSettings.EspDisplayViewService; } }

    public bool IsStyleKeep { get => Style.Length == 0; set { if (value) Style = ""; } }

    public bool IsStyleGauge { get => Style == AppSettings.EspDisplayStyleGauge; set { if (value) Style = AppSettings.EspDisplayStyleGauge; } }

    public bool IsStyleBar { get => Style == AppSettings.EspDisplayStyleBar; set { if (value) Style = AppSettings.EspDisplayStyleBar; } }

    /// <summary>True when sending to the display is switched off in Settings (read once when the window opens).</summary>
    public bool IsDisplayOff { get; }

    /// <summary>"Could not save: ..." after a failed Apply/OK, otherwise null.</summary>
    public string? SaveError
    {
        get => _saveError;
        private set
        {
            if (SetProperty(ref _saveError, value))
            {
                OnPropertyChanged(nameof(HasSaveError));
            }
        }
    }

    public bool HasSaveError => !string.IsNullOrEmpty(_saveError);

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public ICommand ApplyCommand { get; }

    public ICommand OkCommand { get; }

    public ICommand CancelCommand { get; }

    /// <summary>Raised with true after OK saved, false on Cancel; the window closes itself.</summary>
    public event Action<bool>? RequestClose;

    /// <summary>Saves the two fields and keeps the window open. Returns false (with <see cref="SaveError"/> set) when saving failed.</summary>
    public async Task<bool> ApplyAsync()
    {
        if (IsSaving)
        {
            return false;
        }

        IsSaving = true;
        SaveError = null;
        try
        {
            var view = View;
            var style = Style;
            await _session.UpdateAsync(s => s with { EspDisplayView = view, EspDisplayStyle = style }).ConfigureAwait(true);
            return true;
        }
        catch (Exception ex)
        {
            SaveError = $"Could not save: {ex.Message}";
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>Saves like <see cref="ApplyAsync"/> and closes the window on success.</summary>
    public async Task OkAsync()
    {
        if (await ApplyAsync().ConfigureAwait(true))
        {
            RequestClose?.Invoke(true);
        }
    }

    private void RaiseCommandStates()
    {
        (ApplyCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (OkCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
