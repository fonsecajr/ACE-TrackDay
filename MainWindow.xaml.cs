using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AcTrackDay.Models;
using AcTrackDay.Services;

namespace AcTrackDay;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private TrackDayProfile _current;
    private bool _updatingUi;

    public MainWindow()
    {
        InitializeComponent();
        _current = TrackDayPresets.Clone(TrackDayPresets.BuiltIn[0]);

        BuildPresetButtons();
        SyncUiFromProfile(_current);
        RefreshSaveSummary();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _timer.Tick += (_, _) => PollAceStatus();
        Loaded += (_, _) =>
        {
            PollAceStatus();
            _timer.Start();
        };
    }

    private void BuildPresetButtons()
    {
        PresetsGrid.Children.Clear();
        for (int i = 0; i < TrackDayPresets.BuiltIn.Count; i++)
        {
            var preset = TrackDayPresets.BuiltIn[i];
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = preset.Name,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = (Brush)FindResource("TextPrimary")
            });
            stack.Children.Add(new TextBlock
            {
                Text = preset.Subtitle,
                FontSize = 10.5,
                Foreground = (Brush)FindResource("TextSecondary"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });

            var btn = new Button
            {
                Style = (Style)FindResource("PresetButton"),
                Content = stack,
                Margin = new Thickness(i == 0 ? 0 : 4, 0, i == TrackDayPresets.BuiltIn.Count - 1 ? 0 : 4, 0)
            };
            btn.Click += (_, _) =>
            {
                _current = TrackDayPresets.Clone(preset);
                SyncUiFromProfile(_current);
                RefreshSaveSummary();
                SetStatus($"Loaded preset '{preset.Name}'. Click APPLY TRACK DAY PROFILE to write to ACE.");
            };
            PresetsGrid.Children.Add(btn);
        }
    }

    private void PollAceStatus()
    {
        bool running = GameModeSaveService.IsAceRunning();
        if (running)
        {
            AceStatusDot.Fill = (Brush)FindResource("AccentRed");
            AceStatusPill.Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x12, 0x19));
            AceStatusPill.BorderBrush = new SolidColorBrush(Color.FromRgb(0x6B, 0x1D, 0x33));
            AceStatusText.Foreground = (Brush)FindResource("AccentRed");
            AceStatusText.Text = "ACE RUNNING (CLOSE TO APPLY)";
        }
        else
        {
            AceStatusDot.Fill = (Brush)FindResource("AccentGreen");
            AceStatusPill.Background = new SolidColorBrush(Color.FromRgb(0x10, 0x26, 0x1D));
            AceStatusPill.BorderBrush = new SolidColorBrush(Color.FromRgb(0x1D, 0x5A, 0x42));
            AceStatusText.Foreground = (Brush)FindResource("AccentGreen");
            AceStatusText.Text = "ACE CLOSED (READY)";
        }
    }

    private void RefreshSaveSummary()
    {
        var summary = GameModeSaveService.Inspect(_current.Mode);
        if (!summary.Exists)
        {
            SaveInfoText.Text = $"Save not found yet for {_current.Mode} — open that mode once in ACE.";
            RestoreBtn.IsEnabled = false;
            return;
        }

        string trackLabel = string.IsNullOrWhiteSpace(summary.LayoutName)
            ? summary.TrackName
            : $"{summary.TrackName} ({summary.LayoutName})";
        SaveInfoText.Text = $"Current save: {trackLabel} • Track max slots: {summary.TrackMaxSlots} • Saved AI: {summary.NumOpponents} ({summary.DurationMinutes} min, {summary.MinStrength}–{summary.MaxStrength}%)";
        RestoreBtn.IsEnabled = summary.HasBackup;
    }

    private void SyncUiFromProfile(TrackDayProfile p)
    {
        _updatingUi = true;
        try
        {
            ModeCombo.SelectedIndex = (int)p.Mode;
            AggressionCombo.SelectedIndex = (int)p.Aggression;
            OpponentsSlider.Value = Math.Clamp(p.NumOpponents, 5, 50);
            DurationSlider.Value = Math.Clamp(p.DurationMinutes, 15, 240);
            MinStrSlider.Value = Math.Clamp(p.MinStrength, 40, 95);
            MaxStrSlider.Value = Math.Clamp(p.MaxStrength, 50, 100);
            MultiClassChk.IsChecked = p.OpenMultiClass;
            StartBackChk.IsChecked = p.StartFromBack;
            StartBackChk.IsEnabled = p.Mode == TrackDayMode.InstantRaceWeave;
            UpdateLabels();
        }
        finally
        {
            _updatingUi = false;
        }
    }

    private void ReadUiIntoProfile()
    {
        _current.Mode = (TrackDayMode)Math.Max(0, ModeCombo.SelectedIndex);
        _current.Aggression = (AiAggression)Math.Max(0, AggressionCombo.SelectedIndex);
        _current.NumOpponents = (int)Math.Round(OpponentsSlider.Value);
        _current.DurationMinutes = (int)Math.Round(DurationSlider.Value);
        _current.MinStrength = (int)Math.Round(MinStrSlider.Value);
        _current.MaxStrength = Math.Max(_current.MinStrength, (int)Math.Round(MaxStrSlider.Value));
        _current.OpenMultiClass = MultiClassChk.IsChecked == true;
        _current.StartFromBack = StartBackChk.IsChecked == true;
    }

    private void UpdateLabels()
    {
        int opp = (int)Math.Round(OpponentsSlider.Value);
        OpponentsVal.Text = $"{opp} AI cars";

        int mins = (int)Math.Round(DurationSlider.Value);
        DurationVal.Text = mins >= 60 ? $"{mins} min ({mins / 60.0:0.#}h)" : $"{mins} min";

        int minS = (int)Math.Round(MinStrSlider.Value);
        int maxS = Math.Max(minS, (int)Math.Round(MaxStrSlider.Value));
        MinStrVal.Text = $"{minS}%";
        MaxStrVal.Text = $"{maxS}%";
    }

    private void ModeCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingUi || !IsLoaded) return;
        ReadUiIntoProfile();
        StartBackChk.IsEnabled = _current.Mode == TrackDayMode.InstantRaceWeave;
        RefreshSaveSummary();
    }

    private void Slider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingUi || !IsLoaded) return;
        if (MaxStrSlider.Value < MinStrSlider.Value)
            MaxStrSlider.Value = MinStrSlider.Value;
        UpdateLabels();
        ReadUiIntoProfile();
    }

    private void AnyControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingUi || !IsLoaded) return;
        ReadUiIntoProfile();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (GameModeSaveService.IsAceRunning())
        {
            SetStatus("Please close Assetto Corsa EVO before applying (ACE overwrites .gamemodesave while open).");
            return;
        }

        ReadUiIntoProfile();
        var (ok, msg) = GameModeSaveService.ApplyProfile(_current);
        SetStatus(msg);
        if (ok) RefreshSaveSummary();
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (GameModeSaveService.IsAceRunning())
        {
            SetStatus("Please close Assetto Corsa EVO before restoring a backup.");
            return;
        }

        ReadUiIntoProfile();
        var (_, msg) = GameModeSaveService.RestoreBackup(_current.Mode);
        SetStatus(msg);
        RefreshSaveSummary();
    }

    private void LaunchSteam_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SetStatus(GameModeSaveService.LaunchAceThroughSteam());
        }
        catch (Exception ex)
        {
            SetStatus($"Launch failed: {ex.Message}");
        }
    }

    private void SetStatus(string msg) => FooterStatus.Text = msg;
}
