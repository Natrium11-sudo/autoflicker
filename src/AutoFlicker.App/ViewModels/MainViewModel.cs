using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using AutoFlicker.App.Resources;
using AutoFlicker.App.Services;
using AutoFlicker.Core;
using Localization = AutoFlicker.Core.Localization;

namespace AutoFlicker.App.ViewModels;

/// <summary>Everything the window shows and does.</summary>
public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly FlickerRunner _runner = new();
    private readonly HotkeyService? _hotkeys;
    private readonly MouseHookService? _mouseHook;
    private readonly TrayService? _tray;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _liveTimer;
    private readonly bool _systemIntegration;

    private string _statusText = "";
    private string _clicksText = "0";
    private string _runtimeText = "00:00";
    private string _liveCpsText = "0";
    private double _progressValue;
    private bool _isRunning;
    private bool _isPaused;
    private bool _isProTab;
    private bool _isRecording;
    private int _sessionClicks;
    private bool _disposed;
    private int _lastLiveClicks;
    private DateTime _lastLiveStamp = DateTime.UtcNow;
    private DateTime _lastRecordedClick = DateTime.MinValue;
    private string _profileName = "";
    private Profile? _selectedProfile;
    private string _hotkeyStartText = "F6";
    private string _hotkeyPauseText = "F7";
    private string _hotkeyEmergencyText = "F8";

    public MainViewModel(SettingsService settingsService, bool systemIntegration = true)
    {
        _settingsService = settingsService;
        _systemIntegration = systemIntegration;
        Settings = settingsService.Load();
        Localizer.Instance.SetLanguage(Settings.Language);

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveNow(); };

        _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _liveTimer.Tick += (_, _) => UpdateLiveRate();

        _runner.Progress += OnProgress;
        _runner.Countdown += OnCountdown;
        _runner.Stopped += OnRunnerStopped;

        RefreshThemes();
        ReloadSteps();
        ReloadProfiles();
        UpdateHotkeyTexts();
        ApplyTheme();

        if (systemIntegration)
        {
            _hotkeys = new HotkeyService();
            _hotkeys.StartStopRequested += ToggleStart;
            _hotkeys.PauseRequested += TogglePause;
            _hotkeys.EmergencyRequested += EmergencyStop;
            RegisterHotkeys(silentOnError: true);

            _mouseHook = new MouseHookService();
            _mouseHook.Clicked += OnRecordedClick;

            _tray = new TrayService();
            _tray.ShowRequested += () => ShowWindowRequested?.Invoke();
            _tray.ExitRequested += () => ExitRequested?.Invoke();
            _tray.SetLanguage(Settings.Language, Localization.Get(Settings.Language, "stat.idle"));
            UpdateTrayVisibility();
        }

        StatusText = L("stat.idle");
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? ShowWindowRequested;
    public event Action? ExitRequested;

    public AppSettings Settings { get; }

    public FlickerOptions Options => Settings.Options;

    public string Language => Settings.Language;

    public string Version => typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.1.1";

    public ObservableCollection<SequenceStepVm> Steps { get; } = new();

    public ObservableCollection<Profile> Profiles { get; } = new();

    public ObservableCollection<ThemeVm> Themes { get; } = new();

    public RelayCommand SetModeCommand => new(parameter =>
    {
        if (parameter is string text && Enum.TryParse<FlickerMode>(text, true, out var mode)) Mode = mode;
    });

    public RelayCommand SetCpsCommand => new(parameter =>
    {
        if (parameter is string text && double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var cps))
        {
            ClicksPerSecond = cps;
        }
    });

    public RelayCommand StartStopCommand => new(ToggleStart);

    public RelayCommand PauseCommand => new(TogglePause);

    public RelayCommand EmergencyCommand => new(EmergencyStop);

    public RelayCommand ResetStatsCommand => new(() =>
    {
        _sessionClicks = 0;
        ClicksText = "0";
        RuntimeText = "00:00";
        LiveCpsText = "0";
        ProgressValue = 0;
    });

    public RelayCommand ShowSimpleCommand => new(() => IsProTab = false);

    public RelayCommand ShowProCommand => new(() => IsProTab = true);

    public RelayCommand CapturePositionCommand => new(() =>
    {
        var (x, y) = NativeMouse.CursorPosition();
        PositionX = x;
        PositionY = y;
        UseFixedPosition = true;
        StatusText = Localization.Get(Language, "pos.captured", x, y);
    });

    public RelayCommand RecordCommand => new(ToggleRecording);

    public RelayCommand AddCursorStepCommand => new(() =>
    {
        var (x, y) = NativeMouse.CursorPosition();
        AddStep(new SequenceStep { X = x, Y = y, DelayAfterMs = 250 });
        Mode = FlickerMode.Sequence;
    });

    public RelayCommand RemoveStepCommand => new(parameter =>
    {
        if (parameter is SequenceStepVm step) RemoveStep(step);
    });

    public RelayCommand ClearStepsCommand => new(() =>
    {
        Steps.Clear();
        RenumberSteps();
        MarkDirty();
    });

    public RelayCommand CycleStepButtonCommand => new(parameter =>
    {
        if (parameter is not SequenceStepVm step) return;
        step.Model.Button = step.Model.Button switch
        {
            MouseButtonKind.Left => MouseButtonKind.Right,
            MouseButtonKind.Right => MouseButtonKind.Middle,
            _ => MouseButtonKind.Left,
        };
        step.RaiseLabel();
        MarkDirty();
    });

    public RelayCommand ToggleStepClickTypeCommand => new(parameter =>
    {
        if (parameter is not SequenceStepVm step) return;
        step.Model.ClickType = step.Model.ClickType == ClickKind.Single ? ClickKind.Double : ClickKind.Single;
        MarkDirty();
        OnPropertyChanged(nameof(StepsSummary));
    });

    public RelayCommand SaveProfileCommand => new(SaveProfile);

    public RelayCommand LoadProfileCommand => new(LoadProfile);

    public RelayCommand DeleteProfileCommand => new(DeleteProfile);

    public RelayCommand ExportProfileCommand => new(ExportProfile);

    public RelayCommand ImportProfileCommand => new(ImportProfile);

    public RelayCommand SetLanguageCommand => new(parameter =>
    {
        if (parameter is string language) SetLanguage(language);
    });

    public RelayCommand ApplyAccentCommand => new(() =>
    {
        if (!ThemeCatalog.IsHexColor(Settings.CustomAccent))
        {
            StatusText = L("pro.accent_hex");
            return;
        }
        ApplyTheme();
        MarkDirty();
    });

    public RelayCommand ResetAccentCommand => new(() =>
    {
        Settings.CustomAccent = "";
        OnPropertyChanged(nameof(CustomAccent));
        ApplyTheme();
        MarkDirty();
    });

    public RelayCommand OpenDesignCommand => new(() => IsProTab = true);

    // ---- Mode -------------------------------------------------------------

    public FlickerMode Mode
    {
        get => Options.Mode;
        set
        {
            if (Options.Mode == value) return;
            Options.Mode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsModeSingle));
            OnPropertyChanged(nameof(IsModeTurbo));
            OnPropertyChanged(nameof(IsModeRandom));
            OnPropertyChanged(nameof(IsModeSequence));
            OnPropertyChanged(nameof(IsModeHold));
            OnPropertyChanged(nameof(IsModeToggle));
            OnPropertyChanged(nameof(CurrentModeTitle));
            OnPropertyChanged(nameof(CurrentModeDescription));
            OnPropertyChanged(nameof(SpeedMax));
            OnPropertyChanged(nameof(SpeedSlider));
            OnPropertyChanged(nameof(IntervalText));
            OnPropertyChanged(nameof(IsSequenceMode));
            OnPropertyChanged(nameof(ShowSpeedSection));
            MarkDirty();
        }
    }

    public bool IsModeSingle { get => Mode == FlickerMode.Single; set { if (value) Mode = FlickerMode.Single; } }
    public bool IsModeTurbo { get => Mode == FlickerMode.Turbo; set { if (value) Mode = FlickerMode.Turbo; } }
    public bool IsModeRandom { get => Mode == FlickerMode.Random; set { if (value) Mode = FlickerMode.Random; } }
    public bool IsModeSequence { get => Mode == FlickerMode.Sequence; set { if (value) Mode = FlickerMode.Sequence; } }
    public bool IsModeHold { get => Mode == FlickerMode.Hold; set { if (value) Mode = FlickerMode.Hold; } }
    public bool IsModeToggle { get => Mode == FlickerMode.Toggle; set { if (value) Mode = FlickerMode.Toggle; } }

    public bool IsSequenceMode => Mode == FlickerMode.Sequence;

    public bool ShowSpeedSection => Mode != FlickerMode.Sequence && Mode != FlickerMode.Hold;

    public string CurrentModeTitle => L("mode." + Mode.ToString().ToLowerInvariant());

    public string CurrentModeDescription => L("mode." + Mode.ToString().ToLowerInvariant() + ".desc");

    // ---- Speed ------------------------------------------------------------

    public double ClicksPerSecond
    {
        get => Options.ClicksPerSecond;
        set
        {
            var clamped = Math.Clamp(double.IsFinite(value) ? value : 10, FlickerOptions.MinCps, SpeedMax);
            if (Math.Abs(Options.ClicksPerSecond - clamped) < 0.0001) return;
            Options.ClicksPerSecond = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpsDisplay));
            OnPropertyChanged(nameof(CpsText));
            OnPropertyChanged(nameof(SpeedSlider));
            OnPropertyChanged(nameof(IntervalText));
            MarkDirty();
        }
    }

    public double SpeedMax => Mode == FlickerMode.Turbo ? FlickerOptions.MaxCps : 100;

    /// <summary>Slider position 0..100, mapped so low speeds are easy to hit.</summary>
    public double SpeedSlider
    {
        get
        {
            var max = SpeedMax;
            var cps = Math.Clamp(Options.ClicksPerSecond, FlickerOptions.MinCps, max);
            var ratio = (cps - FlickerOptions.MinCps) / Math.Max(0.0001, max - FlickerOptions.MinCps);
            return Math.Sqrt(Math.Clamp(ratio, 0, 1)) * 100;
        }
        set
        {
            var max = SpeedMax;
            var ratio = Math.Clamp(value / 100.0, 0, 1);
            var cps = FlickerOptions.MinCps + ratio * ratio * (max - FlickerOptions.MinCps);
            ClicksPerSecond = Math.Round(cps, 2);
        }
    }

    public string CpsDisplay => RunPolicy.FormatNumber(Options.ClicksPerSecond);

    public string CpsText
    {
        get => CpsDisplay;
        set
        {
            var text = (value ?? "").Trim().Replace(',', '.');
            if (double.TryParse(text, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var cps))
                ClicksPerSecond = cps;
            OnPropertyChanged();
        }
    }

    public string IntervalText
    {
        get
        {
            var interval = IntervalEngine.BaseIntervalMs(Options);
            return Localization.Get(Language, "speed.interval_hint", RunPolicy.FormatNumber(Math.Round(interval, 1)));
        }
    }

    // ---- Mouse button -----------------------------------------------------

    public MouseButtonKind Button
    {
        get => Options.Button;
        set
        {
            if (Options.Button == value) return;
            Options.Button = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLeft));
            OnPropertyChanged(nameof(IsRight));
            OnPropertyChanged(nameof(IsMiddle));
            MarkDirty();
        }
    }

    public bool IsLeft { get => Button == MouseButtonKind.Left; set { if (value) Button = MouseButtonKind.Left; } }
    public bool IsRight { get => Button == MouseButtonKind.Right; set { if (value) Button = MouseButtonKind.Right; } }
    public bool IsMiddle { get => Button == MouseButtonKind.Middle; set { if (value) Button = MouseButtonKind.Middle; } }

    public ClickKind ClickType
    {
        get => Options.ClickType;
        set
        {
            if (Options.ClickType == value) return;
            Options.ClickType = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSingleClick));
            OnPropertyChanged(nameof(IsDoubleClick));
            MarkDirty();
        }
    }

    public bool IsSingleClick { get => ClickType == ClickKind.Single; set { if (value) ClickType = ClickKind.Single; } }
    public bool IsDoubleClick { get => ClickType == ClickKind.Double; set { if (value) ClickType = ClickKind.Double; } }

    public int HoldDurationMs
    {
        get => Options.HoldDurationMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 5000);
            if (Options.HoldDurationMs == clamped) return;
            Options.HoldDurationMs = clamped;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    // ---- Position ---------------------------------------------------------

    public bool UseFixedPosition
    {
        get => Options.UseFixedPosition;
        set
        {
            if (Options.UseFixedPosition == value) return;
            Options.UseFixedPosition = value;
            if (value && Options.PositionX == 0 && Options.PositionY == 0)
            {
                var (x, y) = NativeMouse.CursorPosition();
                Options.PositionX = x;
                Options.PositionY = y;
                OnPropertyChanged(nameof(PositionX));
                OnPropertyChanged(nameof(PositionY));
            }
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCursorPosition));
            OnPropertyChanged(nameof(PositionText));
            MarkDirty();
        }
    }

    public bool IsCursorPosition { get => !UseFixedPosition; set { if (value) UseFixedPosition = false; } }

    public int PositionX
    {
        get => Options.PositionX;
        set
        {
            var clamped = Math.Clamp(value, -32000, 32000);
            if (Options.PositionX == clamped) return;
            Options.PositionX = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PositionText));
            MarkDirty();
        }
    }

    public int PositionY
    {
        get => Options.PositionY;
        set
        {
            var clamped = Math.Clamp(value, -32000, 32000);
            if (Options.PositionY == clamped) return;
            Options.PositionY = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PositionText));
            MarkDirty();
        }
    }

    public string PositionText => Options.PositionX == 0 && Options.PositionY == 0
        ? L("pos.none")
        : $"{Options.PositionX} · {Options.PositionY}";

    public bool RandomizePosition
    {
        get => Options.RandomizePosition;
        set
        {
            if (Options.RandomizePosition == value) return;
            Options.RandomizePosition = value;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public int RandomRadiusPx
    {
        get => Options.RandomRadiusPx;
        set
        {
            var clamped = Math.Clamp(value, 0, 2000);
            if (Options.RandomRadiusPx == clamped) return;
            Options.RandomRadiusPx = clamped;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    // ---- Limits and fine tuning ------------------------------------------

    public bool UnlimitedClicks
    {
        get => Options.UnlimitedClicks;
        set
        {
            if (Options.UnlimitedClicks == value) return;
            Options.UnlimitedClicks = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasClickLimit));
            MarkDirty();
        }
    }

    public bool HasClickLimit { get => !UnlimitedClicks; set { if (value) UnlimitedClicks = false; else UnlimitedClicks = true; } }

    public int MaxClicks
    {
        get => Options.MaxClicks;
        set
        {
            var clamped = Math.Clamp(value, 1, FlickerOptions.MaxClicksLimit);
            if (Options.MaxClicks == clamped) return;
            Options.MaxClicks = clamped;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public bool UseDurationLimit
    {
        get => Options.UseDurationLimit;
        set
        {
            if (Options.UseDurationLimit == value) return;
            Options.UseDurationLimit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasDurationLimit));
            MarkDirty();
        }
    }

    public bool HasDurationLimit { get => UseDurationLimit; set => UseDurationLimit = value; }

    public int DurationSeconds
    {
        get => Math.Max(1, (int)Math.Round(Options.DurationMs / 1000.0));
        set
        {
            var clamped = Math.Clamp(value, 1, 86_400);
            if (DurationSeconds == clamped) return;
            Options.DurationMs = clamped * 1000;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public int StartDelayMs
    {
        get => Options.StartDelayMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 60_000);
            if (Options.StartDelayMs == clamped) return;
            Options.StartDelayMs = clamped;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public double JitterPercent
    {
        get => Options.JitterPercent;
        set
        {
            var clamped = Math.Clamp(value, 0, 95);
            if (Math.Abs(Options.JitterPercent - clamped) < 0.001) return;
            Options.JitterPercent = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(JitterText));
            MarkDirty();
        }
    }

    public string JitterText => Math.Round(JitterPercent) + " %";

    public bool UseMinIntervalGuarantee
    {
        get => Options.UseMinIntervalGuarantee;
        set
        {
            if (Options.UseMinIntervalGuarantee == value) return;
            Options.UseMinIntervalGuarantee = value;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public int MinIntervalGuaranteeMs
    {
        get => Options.MinIntervalGuaranteeMs;
        set
        {
            var clamped = Math.Clamp(value, 1, 60_000);
            if (Options.MinIntervalGuaranteeMs == clamped) return;
            Options.MinIntervalGuaranteeMs = clamped;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    // ---- Sequence ---------------------------------------------------------

    public bool SequenceLoop
    {
        get => Options.SequenceLoop;
        set
        {
            if (Options.SequenceLoop == value) return;
            Options.SequenceLoop = value;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            if (_isRecording == value) return;
            _isRecording = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RecordButtonText));
            OnPropertyChanged(nameof(StatusText));
            if (!string.IsNullOrEmpty(_statusText) && value) StatusText = L("seq.recording");
        }
    }

    public string RecordButtonText => IsRecording ? L("btn.record_stop") : L("btn.record");

    public string StepsSummary => Localization.Get(Language, "seq.count", Steps.Count);

    public bool HasSteps => Steps.Count > 0;

    // ---- Hotkeys ----------------------------------------------------------

    public string HotkeyStartText { get => _hotkeyStartText; private set { _hotkeyStartText = value; OnPropertyChanged(); } }
    public string HotkeyPauseText { get => _hotkeyPauseText; private set { _hotkeyPauseText = value; OnPropertyChanged(); } }
    public string HotkeyEmergencyText { get => _hotkeyEmergencyText; private set { _hotkeyEmergencyText = value; OnPropertyChanged(); } }

    // ---- Profiles ---------------------------------------------------------

    public string ProfileName
    {
        get => _profileName;
        set
        {
            if (_profileName == value) return;
            _profileName = value ?? "";
            OnPropertyChanged();
        }
    }

    public Profile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (ReferenceEquals(_selectedProfile, value)) return;
            _selectedProfile = value;
            OnPropertyChanged();
            if (value is not null) ProfileName = value.Name;
        }
    }

    // ---- Design and system ------------------------------------------------

    public IReadOnlyList<string> ThemeIds => ThemeCatalog.All.Select(t => t.Id).ToList();

    public string ThemeId
    {
        get => Settings.ThemeId;
        set
        {
            if (string.IsNullOrEmpty(value)) return;
            var theme = ThemeCatalog.GetById(value);
            if (Settings.ThemeId == theme.Id) return;
            Settings.ThemeId = theme.Id;
            OnPropertyChanged();
            ApplyTheme();
            MarkDirty();
        }
    }

    public string ThemeName => ThemeCatalog.GetById(Settings.ThemeId).Name(Language);

    public string CustomAccent
    {
        get => Settings.CustomAccent;
        set
        {
            var text = (value ?? "").Trim();
            if (Settings.CustomAccent == text) return;
            Settings.CustomAccent = text;
            OnPropertyChanged();
            ApplyTheme();
            MarkDirty();
        }
    }

    public bool IsGerman => Settings.Language == "de";
    public bool IsEnglish => Settings.Language == "en";

    public bool TrayEnabled
    {
        get => Settings.TrayEnabled;
        set
        {
            if (Settings.TrayEnabled == value) return;
            Settings.TrayEnabled = value;
            OnPropertyChanged();
            UpdateTrayVisibility();
            MarkDirty();
        }
    }

    public bool TopMost
    {
        get => Settings.TopMost;
        set
        {
            if (Settings.TopMost == value) return;
            Settings.TopMost = value;
            OnPropertyChanged();
            TopMostChanged?.Invoke(value);
            MarkDirty();
        }
    }

    public event Action<bool>? TopMostChanged;

    // ---- Run state --------------------------------------------------------

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value) return;
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StartButtonText));
            OnPropertyChanged(nameof(CanEditSettings));
            _liveTimer.IsEnabled = value;
            _lastLiveClicks = 0;
            _lastLiveStamp = DateTime.UtcNow;
        }
    }

    public bool IsPaused
    {
        get => _isPaused;
        private set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PauseButtonText));
        }
    }

    public bool CanEditSettings => !IsRunning;

    public string StartButtonText => IsRunning ? L("btn.stop") : L("btn.start");

    public string PauseButtonText => IsPaused ? L("btn.resume") : L("btn.pause");

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (_statusText == value) return;
            _statusText = value;
            OnPropertyChanged();
            _tray?.SetTooltip(value, Language);
        }
    }

    public string ClicksText { get => _clicksText; private set { _clicksText = value; OnPropertyChanged(); } }
    public string RuntimeText { get => _runtimeText; private set { _runtimeText = value; OnPropertyChanged(); } }
    public string LiveCpsText { get => _liveCpsText; private set { _liveCpsText = value; OnPropertyChanged(); } }
    public double ProgressValue { get => _progressValue; private set { _progressValue = value; OnPropertyChanged(); } }

    public bool IsProTab
    {
        get => _isProTab;
        set
        {
            if (_isProTab == value) return;
            _isProTab = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSimpleTab));
        }
    }

    public bool IsSimpleTab { get => !IsProTab; set { if (value) IsProTab = false; } }

    // ---- Actions ----------------------------------------------------------

    public void ToggleStart()
    {
        if (IsRunning)
        {
            _runner.Stop();
            return;
        }

        Options.Normalize();
        if (Options.Mode == FlickerMode.Sequence && Steps.Count == 0)
        {
            StatusText = L("msg.seq_empty");
            IsProTab = true;
            return;
        }

        if (Options.Mode == FlickerMode.Sequence) StepsToModel();
        _sessionClicks = 0;
        ClicksText = "0";
        RuntimeText = "00:00";
        ProgressValue = 0;
        IsPaused = false;
        IsRunning = true;
        StatusText = L("stat.running");
        _runner.Start(Options, Steps.Select(s => s.Model).ToList());
    }

    public void TogglePause()
    {
        if (!IsRunning) return;
        if (IsPaused)
        {
            _runner.Resume();
            IsPaused = false;
            StatusText = L("stat.running");
        }
        else
        {
            _runner.Pause();
            IsPaused = true;
            StatusText = L("stat.paused");
        }
    }

    public void EmergencyStop()
    {
        if (IsRunning) _runner.Stop();
        IsPaused = false;
        if (!IsRunning) StatusText = L("stat.idle");
    }

    public bool TrySetHotkey(string role, Hotkey hotkey)
    {
        if (!hotkey.IsValid) return false;

        var start = ParseHotkey(Settings.HotkeyStart);
        var pause = ParseHotkey(Settings.HotkeyPause);
        var emergency = ParseHotkey(Settings.HotkeyEmergency);

        switch (role)
        {
            case "start": start = hotkey; break;
            case "pause": pause = hotkey; break;
            case "emergency": emergency = hotkey; break;
            default: return false;
        }

        if (start == pause || start == emergency || pause == emergency)
        {
            StatusText = L("pro.hotkey_taken");
            return false;
        }

        if (_hotkeys is not null && !_hotkeys.TryRegister(start, pause, emergency, out var failedRole))
        {
            StatusText = failedRole switch
            {
                "start" => L("pro.hotkey_taken"),
                "pause" => L("pro.hotkey_taken"),
                _ => L("pro.hotkey_invalid"),
            };
            UpdateHotkeyTexts();
            return false;
        }

        Settings.HotkeyStart = HotkeyParser.Format(start);
        Settings.HotkeyPause = HotkeyParser.Format(pause);
        Settings.HotkeyEmergency = HotkeyParser.Format(emergency);
        UpdateHotkeyTexts();
        StatusText = L("msg.saved");
        MarkDirty();
        return true;
    }

    private Hotkey ParseHotkey(string text) => HotkeyParser.TryParse(text, out var hotkey) ? hotkey : Hotkey.None;

    private void RegisterHotkeys(bool silentOnError)
    {
        if (_hotkeys is null) return;
        var start = ParseHotkey(Settings.HotkeyStart);
        var pause = ParseHotkey(Settings.HotkeyPause);
        var emergency = ParseHotkey(Settings.HotkeyEmergency);
        if (start.IsValid && pause.IsValid && emergency.IsValid &&
            _hotkeys.TryRegister(start, pause, emergency, out _))
            return;

        // Fall back to safe defaults so the app is always usable.
        var fallbackStart = new Hotkey(0x75, false, false, false, false);   // F6
        var fallbackPause = new Hotkey(0x76, false, false, false, false);   // F7
        var fallbackEmergency = new Hotkey(0x77, false, false, false, false); // F8
        if (_hotkeys.TryRegister(fallbackStart, fallbackPause, fallbackEmergency, out var failed))
        {
            Settings.HotkeyStart = "F6";
            Settings.HotkeyPause = "F7";
            Settings.HotkeyEmergency = "F8";
            UpdateHotkeyTexts();
            if (!silentOnError) StatusText = L("pro.hotkey_taken");
        }
        else if (!silentOnError)
        {
            StatusText = L("pro.hotkey_invalid");
        }
    }

    private void UpdateHotkeyTexts()
    {
        HotkeyStartText = HotkeyParser.Format(ParseHotkey(Settings.HotkeyStart));
        HotkeyPauseText = HotkeyParser.Format(ParseHotkey(Settings.HotkeyPause));
        HotkeyEmergencyText = HotkeyParser.Format(ParseHotkey(Settings.HotkeyEmergency));
    }

    private void OnProgress(int clicks, TimeSpan elapsed)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        dispatcher.InvokeAsync(() =>
        {
            _sessionClicks = clicks;
            ClicksText = clicks.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
            RuntimeText = RunPolicy.FormatDuration(elapsed);
            ProgressValue = RunPolicy.Progress(Options, clicks, elapsed);
        }, DispatcherPriority.Background);
    }

    private void OnCountdown(int seconds)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        dispatcher.InvokeAsync(() =>
        {
            StatusText = seconds > 0
                ? Localization.Get(Language, "stat.countdown", seconds)
                : L("stat.running");
        }, DispatcherPriority.Background);
    }

    private void OnRunnerStopped(string reason)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        dispatcher.InvokeAsync(() =>
        {
            IsRunning = false;
            IsPaused = false;
            LiveCpsText = "0";
            ProgressValue = reason == "finished" ? 1 : ProgressValue;
            StatusText = reason switch
            {
                "finished" => L("stat.finished"),
                "empty" => L("msg.seq_empty"),
                "error" => L("msg.error"),
                _ => L("msg.stopped"),
            };
        }, DispatcherPriority.Background);
    }

    private void UpdateLiveRate()
    {
        if (!IsRunning)
        {
            LiveCpsText = "0";
            return;
        }

        var now = DateTime.UtcNow;
        var seconds = (now - _lastLiveStamp).TotalSeconds;
        if (seconds <= 0.01) return;

        var delta = _sessionClicks - _lastLiveClicks;
        _lastLiveClicks = _sessionClicks;
        _lastLiveStamp = now;
        LiveCpsText = RunPolicy.FormatNumber(Math.Round(Math.Max(0, delta / seconds), 1));
    }

    // ---- Sequence helpers -------------------------------------------------

    private void ToggleRecording()
    {
        if (_mouseHook is null)
        {
            IsRecording = false;
            return;
        }

        if (IsRecording)
        {
            _mouseHook.Stop();
            IsRecording = false;
            StatusText = L("stat.idle");
            MarkDirty();
            return;
        }

        Mode = FlickerMode.Sequence;
        if (_mouseHook.Start())
        {
            _lastRecordedClick = DateTime.MinValue;
            IsRecording = true;
        }
        else
        {
            StatusText = L("msg.error");
        }
    }

    private void OnRecordedClick(int x, int y, MouseButtonKind button)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        dispatcher.InvokeAsync(() =>
        {
            if (!IsRecording) return;
            var now = DateTime.UtcNow;
            var delay = _lastRecordedClick == DateTime.MinValue
                ? 250
                : Math.Clamp((int)(now - _lastRecordedClick).TotalMilliseconds, 40, 5000);
            _lastRecordedClick = now;
            AddStep(new SequenceStep { X = x, Y = y, Button = button, DelayAfterMs = delay });
        }, DispatcherPriority.Background);
    }

    public void AddStep(SequenceStep step)
    {
        var vm = new SequenceStepVm(step, Steps.Count + 1);
        vm.PropertyChanged += (_, _) => MarkDirty();
        Steps.Add(vm);
        RenumberSteps();
        MarkDirty();
        OnPropertyChanged(nameof(StepsSummary));
        OnPropertyChanged(nameof(HasSteps));
    }

    private void RemoveStep(SequenceStepVm step)
    {
        if (!Steps.Remove(step)) return;
        RenumberSteps();
        MarkDirty();
        OnPropertyChanged(nameof(StepsSummary));
        OnPropertyChanged(nameof(HasSteps));
    }

    private void RenumberSteps()
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            if (Steps[i].Number == i + 1) continue;
            Steps[i].Number = i + 1;
            Steps[i].RaiseLabel();
        }
        OnPropertyChanged(nameof(StepsSummary));
        OnPropertyChanged(nameof(HasSteps));
    }

    private void ReloadSteps()
    {
        Steps.Clear();
        foreach (var step in Settings.Sequence)
        {
            var vm = new SequenceStepVm(step, Steps.Count + 1);
            vm.PropertyChanged += (_, _) => MarkDirty();
            Steps.Add(vm);
        }
        RenumberSteps();
    }

    private void StepsToModel()
    {
        Settings.Sequence = Steps.Select(s => s.Model.Clone()).ToList();
        MarkDirty();
    }

    // ---- Profiles ---------------------------------------------------------

    public void SaveProfile()
    {
        var name = string.IsNullOrWhiteSpace(ProfileName) ? SelectedProfile?.Name : ProfileName;
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusText = L("profile.empty_name");
            return;
        }

        StepsToModel();
        var existing = Profiles.FirstOrDefault(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        var profile = new Profile
        {
            Name = name.Trim(),
            Options = Options.Clone(),
            Sequence = Steps.Select(s => s.Model.Clone()).ToList(),
        };

        if (existing is not null)
        {
            var index = Profiles.IndexOf(existing);
            Profiles[index] = profile;
            SelectedProfile = profile;
        }
        else
        {
            Profiles.Add(profile);
            SelectedProfile = profile;
        }

        ProfileName = profile.Name;
        Settings.Profiles = Profiles.ToList();
        StatusText = L("profile.saved");
        MarkDirty();
    }

    public void LoadProfile()
    {
        if (SelectedProfile is null) return;
        var profile = SelectedProfile;
        Settings.Options = profile.Options.Clone();
        Settings.Options.Normalize();
        Settings.Sequence = profile.Sequence.Select(s => s.Clone()).ToList();
        ReloadSteps();
        NotifyAll();
        StatusText = L("profile.loaded");
        MarkDirty();
    }

    public void DeleteProfile()
    {
        if (SelectedProfile is null) return;
        Profiles.Remove(SelectedProfile);
        SelectedProfile = null;
        ProfileName = "";
        Settings.Profiles = Profiles.ToList();
        StatusText = L("profile.deleted");
        MarkDirty();
    }

    public void ExportProfile()
    {
        StepsToModel();
        var profile = SelectedProfile is null
            ? new Profile { Name = string.IsNullOrWhiteSpace(ProfileName) ? "Profil" : ProfileName, Options = Options.Clone(), Sequence = Steps.Select(s => s.Model.Clone()).ToList() }
            : new Profile { Name = SelectedProfile.Name, Options = Options.Clone(), Sequence = Steps.Select(s => s.Model.Clone()).ToList() };

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = L("btn.export"),
            Filter = "AutoFlicker (*.json)|*.json",
            FileName = SettingsService.SafeFileName(profile.Name) + ".json",
            InitialDirectory = _settingsService.Folder,
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            _settingsService.ExportProfile(dialog.FileName, profile);
            StatusText = L("profile.export_done");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText = L("msg.error");
        }
    }

    public void ImportProfile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = L("btn.import"),
            Filter = "AutoFlicker (*.json)|*.json|Alle Dateien (*.*)|*.*",
            InitialDirectory = _settingsService.Folder,
        };

        if (dialog.ShowDialog() != true) return;

        var profile = _settingsService.ImportProfile(dialog.FileName);
        if (profile is null)
        {
            StatusText = L("profile.import_failed");
            return;
        }

        Profiles.Add(profile);
        SelectedProfile = profile;
        Settings.Profiles = Profiles.ToList();
        StatusText = L("profile.import_done");
        MarkDirty();
    }

    private void ReloadProfiles()
    {
        Profiles.Clear();
        foreach (var profile in Settings.Profiles) Profiles.Add(profile);
        SelectedProfile = Profiles.FirstOrDefault();
    }

    // ---- Language and theme ----------------------------------------------

    public void SetLanguage(string language)
    {
        language = language == "en" ? "en" : "de";
        if (Settings.Language == language) return;
        Settings.Language = language;
        Localizer.Instance.SetLanguage(language);
        OnPropertyChanged(nameof(IsGerman));
        OnPropertyChanged(nameof(IsEnglish));
        RefreshThemes();
        _tray?.SetLanguage(language, StatusText);
        foreach (var step in Steps) step.RaiseLabel();
        NotifyAll();
        MarkDirty();
    }

    private void RefreshThemes()
    {
        Themes.Clear();
        foreach (var theme in ThemeCatalog.All)
            Themes.Add(new ThemeVm(theme.Id, theme.Name(Language), theme.Accent, theme.Surface, theme.Background, theme.IsDark));
        OnPropertyChanged(nameof(ThemeName));
    }

    private void ApplyTheme()
    {
        ThemeManager.Apply(ThemeCatalog.GetById(Settings.ThemeId), Settings.CustomAccent);
        OnPropertyChanged(nameof(ThemeName));
    }

    private void UpdateTrayVisibility()
    {
        if (_tray is null) return;
        _tray.Visible = Settings.TrayEnabled;
    }

    public void NotifyTrayBalloon()
    {
        if (_tray is null || !Settings.TrayEnabled) return;
        _tray.Notify(L("tray.balloon_title"), L("tray.balloon_text"));
    }

    // ---- Persistence ------------------------------------------------------

    public void MarkDirty()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        StepsToModel();
        Settings.Profiles = Profiles.ToList();
        Settings.Options.Normalize();
        _settingsService.Save(Settings);
    }

    private void NotifyAll()
    {
        OnPropertyChanged(string.Empty);
        OnPropertyChanged(nameof(CurrentModeTitle));
        OnPropertyChanged(nameof(CurrentModeDescription));
        OnPropertyChanged(nameof(IntervalText));
        OnPropertyChanged(nameof(StepsSummary));
        OnPropertyChanged(nameof(RecordButtonText));
        OnPropertyChanged(nameof(StartButtonText));
        OnPropertyChanged(nameof(PauseButtonText));
        OnPropertyChanged(nameof(PositionText));
        OnPropertyChanged(nameof(ThemeName));
        OnPropertyChanged(nameof(JitterText));
    }

    /// <summary>Fills display values for documentation screenshots.</summary>
    public void ApplyDemoState()
    {
        ClicksText = (12_842).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        RuntimeText = "04:12";
        LiveCpsText = RunFormat(CpsDisplay);
        ProgressValue = UnlimitedClicks ? 0.62 : 0.4;
        StatusText = L("stat.running");
        IsProTab = false;
    }

    private static string RunFormat(string value) => value;

    private string L(string key) => Localization.Get(Language, key);

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_saveTimer.IsEnabled) _saveTimer.Stop();
        SaveNow();
        _mouseHook?.Dispose();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _runner.Dispose();
    }
}
