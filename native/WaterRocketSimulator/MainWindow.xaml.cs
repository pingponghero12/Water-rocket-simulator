using System.Globalization;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;
using StorageUnicodeEncoding = Windows.Storage.Streams.UnicodeEncoding;

namespace WaterRocketSimulator;

public sealed partial class MainWindow : Window
{
    private const int WindowWidth = 1480;
    private const int WindowHeight = 940;

    private readonly List<SimulationSession> _sessions = [];
    private readonly List<ConnectorRow> _connectorRows = [];
    private readonly Dictionary<UiLanguage, string> _languageNames = new()
    {
        [UiLanguage.English] = "English",
        [UiLanguage.ChineseSimplified] = "简体中文",
        [UiLanguage.Japanese] = "日本語",
        [UiLanguage.French] = "Français",
        [UiLanguage.German] = "Deutsch",
        [UiLanguage.Spanish] = "Español",
        [UiLanguage.Russian] = "Русский"
    };

    private SimulationSession? _activeSession;
    private ChartMetric _selectedMetric = ChartMetric.Thrust;
    private bool _initialized;
    private bool _selectionGuard;
    private bool _suppressFormEvents;
    private bool _isRunning;

    public MainWindow()
    {
        InitializeComponent();
        InitializeWindow();
        InitializeSessions();
        InitializeSelectors();
        ApplyLanguage();
        SelectSession(_sessions[0], commitCurrent: false);
        _initialized = true;
    }

    private sealed class ConnectorRow
    {
        public ConnectorRow(
            Grid container,
            TextBlock roleText,
            NumberBox diameterBox,
            NumberBox lengthBox,
            NumberBox lossBox)
        {
            Container = container;
            RoleText = roleText;
            DiameterBox = diameterBox;
            LengthBox = lengthBox;
            LossBox = lossBox;
        }

        public Grid Container { get; }

        public TextBlock RoleText { get; }

        public NumberBox DiameterBox { get; }

        public NumberBox LengthBox { get; }

        public NumberBox LossBox { get; }

        public ConnectorInput Read()
        {
            return new ConnectorInput
            {
                InnerDiameterMm = DiameterBox.Value,
                LengthMm = LengthBox.Value,
                MinorLossCoefficient = LossBox.Value
            };
        }
    }

    private static int ToInteger(double value)
    {
        return double.IsFinite(value) ? (int)Math.Round(value) : int.MinValue;
    }

    private static double FiniteOr(double value, double fallback)
    {
        return double.IsFinite(value) ? value : fallback;
    }

    private void InitializeWindow()
    {
        AppWindow.Title = Localization.Text(AppLanguage.Current, Localization.AppTitle);
        AppWindow.Resize(new SizeInt32(WindowWidth, WindowHeight));

        var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        if (displayArea is null)
        {
            return;
        }

        var workArea = displayArea.WorkArea;
        var width = Math.Min(WindowWidth, workArea.Width);
        var height = Math.Min(WindowHeight, workArea.Height);
        var x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
        var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);
        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private void InitializeSessions()
    {
        _sessions.Add(SimulationSession.CreateBaseline());
        _sessions.Add(SimulationSession.CreateLightweight());
        _sessions.Add(SimulationSession.CreateHydrogen());

        foreach (var session in _sessions)
        {
            session.Description = session.FormatLocalizedMetricSummary();
            AddSessionNavigationItem(session);
        }
    }

    private void InitializeSelectors()
    {
        _suppressFormEvents = true;
        try
        {
            foreach (var language in Enum.GetValues<UiLanguage>())
            {
                LanguageComboBox.Items.Add(new LanguageOption(language, _languageNames[language]));
            }

            LanguageComboBox.SelectedIndex = (int)AppLanguage.Current;
        }
        finally
        {
            _suppressFormEvents = false;
        }
    }

    private void ApplyLanguage()
    {
        var language = AppLanguage.Current;
        AppWindow.Title = Localization.Text(language, Localization.AppTitle);
        PaneAppTitle.Text = Localization.Text(language, Localization.AppTitle);

        NewSimulationButton.Label = Localization.Text(language, Localization.NewSimulation);
        DuplicateButton.Label = Localization.Text(language, Localization.Duplicate);
        ExportCurrentButton.Label = Localization.Text(language, Localization.ExportCurrent);
        ExportAllButton.Label = Localization.Text(language, Localization.ExportAll);
        RunButton.Label = Localization.Text(language, Localization.Run);
        CompactRunButtonText.Text = Localization.Text(language, Localization.Run);

        ParametersHeading.Text = Localization.Text(language, Localization.Parameters);
        BottleBankHeading.Text = Localization.Text(language, Localization.BottleBank);
        BottleTypeLabel.Text = Localization.Text(language, Localization.BottleType);
        BottleCountLabel.Text = Localization.Text(language, Localization.BottleCount);
        BottleCountUnitText.Text = Localization.Text(language, Localization.BottleCountUnit);
        BottleVolumeLabel.Text = Localization.Text(language, Localization.BottleVolume);
        PropulsionHeading.Text = Localization.Text(language, Localization.Propulsion);
        GasLabel.Text = Localization.Text(language, Localization.Gas);
        PressureLabel.Text = Localization.Text(language, Localization.PressureAbsolute);
        OutletDiameterLabel.Text = Localization.Text(language, Localization.OutletDiameter);
        WaterFillLabel.Text = Localization.Text(language, Localization.WaterFill);
        DryMassLabel.Text = Localization.Text(language, Localization.DryMass);
        FlightHeading.Text = Localization.Text(language, Localization.Flight);
        LaunchAngleLabel.Text = Localization.Text(language, Localization.LaunchAngle);
        DragCoefficientLabel.Text = Localization.Text(language, Localization.DragCoefficientCd);
        FrontalAreaLabel.Text = Localization.Text(language, Localization.FrontalArea);
        AdvancedHeading.Text = Localization.Text(language, Localization.Advanced);
        TemperatureLabel.Text = Localization.Text(language, Localization.WaterTemperature);
        WaterDensityLabel.Text = Localization.Text(language, Localization.WaterDensity);
        LiquidDischargeLabel.Text = Localization.Text(language, Localization.DischargeCoefficient);
        GasDischargeLabel.Text = Localization.Text(language, Localization.DischargeCoefficient);
        ConnectorsHeading.Text = Localization.Text(language, Localization.Connectors);
        ConnectorNoteText.Text = Localization.Text(language, Localization.ConnectorNote);
        ConnectorRoleHeader.Text = Localization.Text(language, Localization.ConnectorRole);
        ConnectorDiameterHeader.Text = Localization.Text(language, Localization.ConnectorDiameter);
        ConnectorLengthHeader.Text = Localization.Text(language, Localization.ConnectorLength);
        ConnectorLossHeader.Text = Localization.Text(language, Localization.ConnectorLoss);

        AirGasItem.Content = Localization.GasName(language, "Air");
        HydrogenGasItem.Content = Localization.GasName(language, "Hydrogen");
        NitrogenGasItem.Content = Localization.GasName(language, "Nitrogen");

        PeakThrustMetricLabel.Text = Localization.Text(language, Localization.PeakThrust);
        ImpulseMetricLabel.Text = Localization.Text(language, Localization.Impulse);
        BurnTimeMetricLabel.Text = Localization.Text(language, Localization.BurnTime);
        SpecificImpulseMetricLabel.Text = Localization.Text(language, Localization.SpecificImpulse);
        DeltaVMetricLabel.Text = Localization.Text(language, Localization.DeltaV);
        MaxSpeedMetricLabel.Text = Localization.Text(language, Localization.MaxSpeed);
        ApogeeMetricLabel.Text = Localization.Text(language, Localization.Apogee);
        RangeMetricLabel.Text = Localization.Text(language, Localization.Range);
        FlightTimeMetricLabel.Text = Localization.Text(language, Localization.FlightTime);
        DragLossMetricLabel.Text = Localization.Text(language, Localization.DragLoss);
        MetricLabel.Text = Localization.Text(language, Localization.Metric);
        ModelNoticeText.Text = $"{Localization.Text(language, Localization.ModelVersionFormat).Replace("{0}", SimulationEngine.FormatModelVersion(), StringComparison.Ordinal)} · {Localization.Text(language, Localization.ModelNotice)}";

        SafetyInfoBar.Title = Localization.Text(language, Localization.SafetyNotice);
        SafetyInfoBar.Message = Localization.Text(language, Localization.ModelNotice);
        SettingsSafetyInfoBar.Title = Localization.Text(language, Localization.SafetyNotice);
        SettingsSafetyInfoBar.Message = Localization.Text(language, Localization.ModelNotice);

        SettingsNavItem.Content = Localization.Text(language, Localization.Settings);
        SettingsHeading.Text = Localization.Text(language, Localization.Settings);
        SettingsSubtitleText.Text = Localization.Text(language, Localization.SettingsSubtitle);
        LanguageLabel.Text = Localization.Text(language, Localization.Language);
        LanguageSubtitleText.Text = Localization.Text(language, Localization.LanguageSubtitle);
        AppearanceHeading.Text = Localization.Text(language, Localization.Appearance);
        AppearanceSubtitleText.Text = Localization.Text(language, Localization.AppearanceSubtitle);
        ThemeLabel.Text = Localization.Text(language, Localization.Theme);
        DataHeading.Text = Localization.Text(language, Localization.Export);
        DataSubtitleText.Text = Localization.Text(language, Localization.ExportAll);
        SettingsExportCurrentButton.Content = Localization.Text(language, Localization.ExportCurrent);
        SettingsExportAllButton.Content = Localization.Text(language, Localization.ExportAll);
        ModelHeading.Text = Localization.Text(language, Localization.ModelAssumptions);
        ModelVersionText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Localization.Text(language, Localization.ModelVersionFormat),
            SimulationEngine.FormatModelVersion());
        ModelAssumptionsText.Text = Localization.Text(language, Localization.ModelNotice);
        ReferencesHeading.Text = Localization.Text(language, Localization.References);
        SavedInfoBar.Title = Localization.Text(language, Localization.Settings);
        SavedInfoBar.Message = Localization.Text(language, Localization.Saved);

        ApplyAccessibleNames(language);
        RefreshSessionPresentation();
        RebuildBottlePresetSelector();
        RebuildMetricSelector();
        RebuildThemeSelector();
        UpdateConnectorRowAccessibility();
        UpdateDerivedFormText();
        UpdateSessionHeader();
        UpdateMetricValues(_activeSession);
        UpdateMetricLabels();
        RedrawChart();
    }

    private void ApplyAccessibleNames(UiLanguage language)
    {
        AutomationProperties.SetName(BottlePresetComboBox, Localization.Text(language, Localization.BottleType));
        AutomationProperties.SetName(BottleCountNumberBox, Localization.Text(language, Localization.BottleCount));
        AutomationProperties.SetName(BottleVolumeNumberBox, Localization.Text(language, Localization.BottleVolume));
        AutomationProperties.SetName(GasComboBox, Localization.Text(language, Localization.Gas));
        AutomationProperties.SetName(PressureNumberBox, Localization.Text(language, Localization.PressureAbsolute));
        AutomationProperties.SetName(OutletDiameterNumberBox, Localization.Text(language, Localization.OutletDiameter));
        AutomationProperties.SetName(WaterFillNumberBox, Localization.Text(language, Localization.WaterFill));
        AutomationProperties.SetName(DryMassNumberBox, Localization.Text(language, Localization.DryMass));
        AutomationProperties.SetName(LaunchAngleNumberBox, Localization.Text(language, Localization.LaunchAngle));
        AutomationProperties.SetName(DragCoefficientNumberBox, Localization.Text(language, Localization.DragCoefficientCd));
        AutomationProperties.SetName(FrontalAreaNumberBox, Localization.Text(language, Localization.FrontalArea));
        AutomationProperties.SetName(TemperatureNumberBox, Localization.Text(language, Localization.WaterTemperature));
        AutomationProperties.SetName(WaterDensityNumberBox, Localization.Text(language, Localization.WaterDensity));
        AutomationProperties.SetName(LiquidDischargeNumberBox, Localization.Text(language, Localization.DischargeCoefficient));
        AutomationProperties.SetName(GasDischargeNumberBox, Localization.Text(language, Localization.DischargeCoefficient));
        AutomationProperties.SetName(MetricComboBox, Localization.Text(language, Localization.Metric));
        AutomationProperties.SetName(LanguageComboBox, Localization.Text(language, Localization.Language));
        AutomationProperties.SetName(ThemeComboBox, Localization.Text(language, Localization.Theme));
    }

    private void RebuildMetricSelector()
    {
        var previous = _selectedMetric;
        _suppressFormEvents = true;
        try
        {
            MetricComboBox.Items.Clear();
            foreach (var metric in Enum.GetValues<ChartMetric>())
            {
                MetricComboBox.Items.Add(new MetricOption(metric));
            }

            MetricComboBox.SelectedIndex = (int)previous;
        }
        finally
        {
            _suppressFormEvents = false;
        }

        _selectedMetric = previous;
        UpdateMetricLabels();
    }

    private void RebuildThemeSelector()
    {
        var selectedIndex = RootLayout.RequestedTheme switch
        {
            ElementTheme.Light => 1,
            ElementTheme.Dark => 2,
            _ => 0
        };

        _suppressFormEvents = true;
        try
        {
            ThemeComboBox.Items.Clear();
            ThemeComboBox.Items.Add(Localization.Text(AppLanguage.Current, Localization.ThemeSystem));
            ThemeComboBox.Items.Add(Localization.Text(AppLanguage.Current, Localization.ThemeLight));
            ThemeComboBox.Items.Add(Localization.Text(AppLanguage.Current, Localization.ThemeDark));
            ThemeComboBox.SelectedIndex = selectedIndex;
        }
        finally
        {
            _suppressFormEvents = false;
        }
    }

    private void RebuildBottlePresetSelector()
    {
        var selected = _activeSession?.BottlePreset ?? BottlePreset.TwoLiter;
        _suppressFormEvents = true;
        try
        {
            BottlePresetComboBox.Items.Clear();
            foreach (var preset in Enum.GetValues<BottlePreset>())
            {
                BottlePresetComboBox.Items.Add(new BottlePresetOption(preset));
            }

            BottlePresetComboBox.SelectedIndex = (int)selected;
        }
        finally
        {
            _suppressFormEvents = false;
        }
    }

    private void AddSessionNavigationItem(SimulationSession session)
    {
        var item = new NavigationViewItem
        {
            Content = CreateSessionNavigationContent(session),
            Tag = session.Id,
            ContextFlyout = BuildSessionContextFlyout(session)
        };

        NavView.MenuItems.Add(item);
    }

    private static FrameworkElement CreateSessionNavigationContent(SimulationSession session)
    {
        return new TextBlock
        {
            FontSize = 13,
            Text = session.Name,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
    }

    private MenuFlyout BuildSessionContextFlyout(SimulationSession session)
    {
        var language = AppLanguage.Current;
        var rename = new MenuFlyoutItem
        {
            Text = Localization.Text(language, Localization.Rename),
            Icon = new FontIcon { Glyph = "\uE8AC" },
            Tag = session.Id
        };
        rename.Click += SessionContextRename_Click;

        var export = new MenuFlyoutItem
        {
            Text = Localization.Text(language, Localization.ExportCurrent),
            Icon = new FontIcon { Glyph = "\uE74E" },
            Tag = session.Id
        };
        export.Click += SessionContextExport_Click;

        var delete = new MenuFlyoutItem
        {
            Text = Localization.Text(language, Localization.Delete),
            Icon = new FontIcon { Glyph = "\uE74D" },
            Tag = session.Id
        };
        delete.Click += SessionContextDelete_Click;

        var flyout = new MenuFlyout();
        flyout.Items.Add(rename);
        flyout.Items.Add(export);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(delete);
        return flyout;
    }

    private void UpdateSessionNavigationItem(SimulationSession session)
    {
        var item = FindSessionNavigationItem(session.Id);
        if (item is null)
        {
            return;
        }

        item.Content = CreateSessionNavigationContent(session);
        item.ContextFlyout = BuildSessionContextFlyout(session);
    }

    private NavigationViewItem? FindSessionNavigationItem(string sessionId)
    {
        return NavView.MenuItems
            .OfType<NavigationViewItem>()
            .FirstOrDefault(item => string.Equals(item.Tag as string, sessionId, StringComparison.Ordinal));
    }

    private SimulationSession? FindSessionByNavigationTag(object? tag)
    {
        var id = tag as string;
        return id is null
            ? null
            : _sessions.FirstOrDefault(session => string.Equals(session.Id, id, StringComparison.Ordinal));
    }

    private void SelectSession(SimulationSession session, bool commitCurrent)
    {
        if (commitCurrent && _activeSession is not null && !ReferenceEquals(_activeSession, session))
        {
            CommitActiveSessionFromForm();
        }

        _activeSession = session;
        var item = FindSessionNavigationItem(session.Id);
        if (item is not null)
        {
            _selectionGuard = true;
            try
            {
                NavView.SelectedItem = item;
            }
            finally
            {
                _selectionGuard = false;
            }
        }

        ShowSimulationView();
        ApplySessionToForm(session);
        UpdateSessionHeader();
        UpdateMetricValues(session);
        RedrawChart();
    }

    private void ApplySessionToForm(SimulationSession session)
    {
        _suppressFormEvents = true;
        try
        {
            BottleCountNumberBox.Value = session.BottleCount;
            BottleVolumeNumberBox.Value = session.BottleVolumeLiters;
            BottlePresetComboBox.SelectedIndex = (int)session.BottlePreset;
            GasComboBox.SelectedIndex = session.Gas switch
            {
                "Hydrogen" => 1,
                "Nitrogen" => 2,
                _ => 0
            };
            PressureNumberBox.Value = session.PressureBarAbsolute;
            OutletDiameterNumberBox.Value = session.OutletDiameterMm;
            WaterFillNumberBox.Value = session.WaterFillPercent;
            DryMassNumberBox.Value = session.DryMassKg;
            TemperatureNumberBox.Value = session.WaterTemperatureCelsius;
            WaterDensityNumberBox.Value = session.WaterDensityKgM3;
            LiquidDischargeNumberBox.Value = session.LiquidDischargeCoefficient;
            GasDischargeNumberBox.Value = session.GasDischargeCoefficient;
            LaunchAngleNumberBox.Value = session.LaunchAngleDegrees;
            DragCoefficientNumberBox.Value = session.DragCoefficient;
            FrontalAreaNumberBox.Value = session.FrontalAreaCm2;
            RebuildConnectorRows(session.Connectors);
        }
        finally
        {
            _suppressFormEvents = false;
        }

        UpdateConnectorRowAccessibility();
        UpdateDerivedFormText();
    }

    private void CommitActiveSessionFromForm()
    {
        if (_activeSession is null)
        {
            return;
        }

        var session = _activeSession;
        var previousInputs = session.HasResult ? session.Session_CopyInputs() : null;
        session.BottleCount = ToInteger(BottleCountNumberBox.Value);
        session.BottleVolumeLiters = BottleVolumeNumberBox.Value;
        session.BottlePreset = GetSelectedBottlePreset();
        session.Gas = GasComboBox.SelectedIndex switch
        {
            1 => "Hydrogen",
            2 => "Nitrogen",
            _ => "Air"
        };
        session.PressureBarAbsolute = PressureNumberBox.Value;
        session.OutletDiameterMm = OutletDiameterNumberBox.Value;
        session.WaterFillPercent = WaterFillNumberBox.Value;
        session.DryMassKg = DryMassNumberBox.Value;
        session.WaterTemperatureCelsius = TemperatureNumberBox.Value;
        session.WaterDensityKgM3 = WaterDensityNumberBox.Value;
        session.LiquidDischargeCoefficient = LiquidDischargeNumberBox.Value;
        session.GasDischargeCoefficient = GasDischargeNumberBox.Value;
        session.LaunchAngleDegrees = LaunchAngleNumberBox.Value;
        session.DragCoefficient = DragCoefficientNumberBox.Value;
        session.FrontalAreaCm2 = FrontalAreaNumberBox.Value;
        session.Connectors = _connectorRows.Select(row => row.Read()).ToList();
        session.Description = session.FormatLocalizedMetricSummary();

        if (previousInputs is not null && !session.Session_HasSameInputs(previousInputs))
        {
            session.ApplyResult(null);
            UpdateMetricValues(session);
            QueueRedrawChart();
        }

        UpdateSessionNavigationItem(session);
        UpdateSessionHeader();
        UpdateDerivedFormText();
    }

    private BottlePreset GetSelectedBottlePreset()
    {
        return BottlePresetComboBox.SelectedItem is BottlePresetOption option
            ? option.Preset
            : BottlePreset.Custom;
    }

    private void UpdateSessionHeader()
    {
        if (_activeSession is null)
        {
            SessionHeading.Text = string.Empty;
            SessionSubtitle.Text = string.Empty;
            ChartHintText.Text = string.Empty;
            return;
        }

        SessionHeading.Text = _activeSession.Name;
        SessionSubtitle.Text = _activeSession.Description;
        ChartHintText.Text = _activeSession.Description;
    }

    private void RefreshSessionPresentation()
    {
        foreach (var session in _sessions)
        {
            if (session.Preset != SessionPreset.Custom && !session.IsUserNamed)
            {
                session.Name = Localization.SessionName(
                    AppLanguage.Current,
                    session.Preset,
                    session.PressureBarAbsolute);
            }

            session.Description = session.FormatLocalizedMetricSummary();
            UpdateSessionNavigationItem(session);
        }
    }

    private void UpdateMetricValues(SimulationSession? session)
    {
        if (session is null || !session.HasResult)
        {
            PeakThrustValueText.Text = "--";
            ImpulseValueText.Text = "--";
            BurnTimeValueText.Text = "--";
            SpecificImpulseValueText.Text = "--";
            DeltaVValueText.Text = "--";
            MaxSpeedValueText.Text = "--";
            ApogeeValueText.Text = "--";
            RangeValueText.Text = "--";
            FlightTimeValueText.Text = "--";
            DragLossValueText.Text = "--";
            SampleCountText.Text = string.Create(
                CultureInfo.CurrentCulture,
                $"0 {Localization.Text(AppLanguage.Current, Localization.Samples)}");
            ConnectorVolumeLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.Connectors)}: --";
            BottleneckLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.ConnectorDiameter)}: --";
            PressureDropLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.PressureLoss)}: --";
            LastRunText.Text = string.Empty;
        }
        else
        {
            PeakThrustValueText.Text = session.PeakThrustN.ToString("0.00", CultureInfo.CurrentCulture);
            ImpulseValueText.Text = session.TotalImpulseNs.ToString("0.00", CultureInfo.CurrentCulture);
            BurnTimeValueText.Text = session.BurnTimeSeconds.ToString("0.000", CultureInfo.CurrentCulture);
            SpecificImpulseValueText.Text = session.SpecificImpulseSeconds.ToString("0.00", CultureInfo.CurrentCulture);
            DeltaVValueText.Text = session.DeltaVms.ToString("0.0", CultureInfo.CurrentCulture);
            MaxSpeedValueText.Text = session.MaxSpeedMs.ToString("0.0", CultureInfo.CurrentCulture);
            ApogeeValueText.Text = session.ApogeeMeters.ToString("0.0", CultureInfo.CurrentCulture);
            RangeValueText.Text = session.RangeMeters.ToString("0.0", CultureInfo.CurrentCulture);
            FlightTimeValueText.Text = session.FlightTimeSeconds.ToString("0.000", CultureInfo.CurrentCulture);
            DragLossValueText.Text = (session.DragLossJoules / 1000.0).ToString("0.000", CultureInfo.CurrentCulture);
            SampleCountText.Text = string.Format(
                CultureInfo.CurrentCulture,
                "{0:N0} {1}",
                session.SampleCount,
                Localization.Text(AppLanguage.Current, Localization.Samples));
            ConnectorVolumeLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.Connectors)}: {session.ConnectorVolumeMl:0.0} mL";
            BottleneckLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.ConnectorDiameter)}: {session.BottleneckDiameterMm:0.0} mm";
            PressureDropLabel.Text = $"{Localization.Text(AppLanguage.Current, Localization.PressureLoss)}: {session.MaxConnectorPressureDropBar:0.00} bar";
            LastRunText.Text = session.LastRunUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) ?? string.Empty;
        }

        RunStatusText.Text = _isRunning
            ? Localization.Text(AppLanguage.Current, Localization.Running)
            : session?.HasResult == true
                ? Localization.Text(AppLanguage.Current, Localization.Complete)
                : Localization.Text(AppLanguage.Current, Localization.ReadyToRun);
    }

    private void UpdateMetricLabels()
    {
        var metricText = Localization.Text(AppLanguage.Current, Localization.MetricKey(_selectedMetric));
        var unit = Localization.MetricUnit(_selectedMetric);
        ChartSeriesNameText.Text = $"{metricText} ({unit})";
    }

    private void UpdateDerivedFormText()
    {
        var count = Math.Max(1, ToInteger(BottleCountNumberBox.Value));
        var perBottle = FiniteOr(BottleVolumeNumberBox.Value, 0);
        var total = count * perBottle;
        TotalVolumeText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Localization.Text(AppLanguage.Current, Localization.TotalVolumeFormat),
            count,
            perBottle,
            total);

        var connectors = _connectorRows.Select(row => row.Read()).ToList();
        var connectorCount = connectors.Count;
        var connectorVolumeMl = connectors.Sum(connector =>
            Math.PI * Math.Pow(FiniteOr(connector.InnerDiameterMm, 0), 2) / 4.0 *
            FiniteOr(connector.LengthMm, 0) / 1000.0);
        var outletDiameter = FiniteOr(OutletDiameterNumberBox.Value, 0);
        var bottleneck = connectors.Count == 0
            ? outletDiameter
            : Math.Min(outletDiameter, connectors.Min(connector => FiniteOr(connector.InnerDiameterMm, outletDiameter)));

        ConnectorSummaryText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Localization.Text(AppLanguage.Current, Localization.ConnectorSummaryFormat),
            connectorCount,
            connectorVolumeMl,
            bottleneck);
    }

    private void RebuildConnectorRows(IEnumerable<ConnectorInput> connectors)
    {
        ConnectorRowsPanel.Children.Clear();
        _connectorRows.Clear();

        var requiredCount = Math.Clamp(
            ToInteger(BottleCountNumberBox.Value),
            1,
            20) - 1;
        var existing = connectors.Select(connector => connector.Clone()).ToList();

        for (var index = 0; index < requiredCount; index++)
        {
            AddConnectorRow(index < existing.Count
                ? existing[index]
                : new ConnectorInput());
        }

        UpdateConnectorRoleLabels();
        UpdateDerivedFormText();
    }

    private void AddConnectorRow(ConnectorInput connector)
    {
        var roleText = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 12
        };
        var diameterBox = new NumberBox
        {
            Value = connector.InnerDiameterMm,
            Minimum = 0.5,
            Maximum = 100,
            SmallChange = 0.5,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var lengthBox = new NumberBox
        {
            Value = connector.LengthMm,
            Minimum = 0,
            Maximum = 2000,
            SmallChange = 5,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var lossBox = new NumberBox
        {
            Value = connector.MinorLossCoefficient,
            Minimum = 0,
            Maximum = 50,
            SmallChange = 0.1,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var row = new ConnectorRow(
            new Grid
            {
                ColumnSpacing = 4,
                Children =
                {
                    roleText,
                    diameterBox,
                    lengthBox,
                    lossBox
                }
            },
            roleText,
            diameterBox,
            lengthBox,
            lossBox);

        row.Container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
        row.Container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        row.Container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        row.Container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });
        Grid.SetColumn(diameterBox, 1);
        Grid.SetColumn(lengthBox, 2);
        Grid.SetColumn(lossBox, 3);

        diameterBox.ValueChanged += ConnectorNumberBox_ValueChanged;
        lengthBox.ValueChanged += ConnectorNumberBox_ValueChanged;
        lossBox.ValueChanged += ConnectorNumberBox_ValueChanged;

        _connectorRows.Add(row);
        ConnectorRowsPanel.Children.Add(row.Container);
    }

    private void UpdateConnectorRowAccessibility()
    {
        var language = AppLanguage.Current;
        foreach (var row in _connectorRows)
        {
            AutomationProperties.SetName(row.DiameterBox, Localization.Text(language, Localization.ConnectorDiameter));
            AutomationProperties.SetName(row.LengthBox, Localization.Text(language, Localization.ConnectorLength));
            AutomationProperties.SetName(row.LossBox, Localization.Text(language, Localization.ConnectorLoss));
        }
    }

    private void UpdateConnectorRoleLabels()
    {
        for (var index = 0; index < _connectorRows.Count; index++)
        {
            _connectorRows[index].RoleText.Text = $"{index + 1}-{index + 2}";
        }
    }

    private void Session_RefreshEditedResult()
    {
        if (_initialized && !_suppressFormEvents && _activeSession?.HasResult == true)
        {
            CommitActiveSessionFromForm();
        }
    }

    private void Parameter_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        Session_RefreshEditedResult();
    }

    private void ConnectorNumberBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_suppressFormEvents)
        {
            return;
        }

        UpdateDerivedFormText();
        Session_RefreshEditedResult();
    }

    private void ShowSimulationView()
    {
        SimulationView.Visibility = Visibility.Visible;
        SettingsView.Visibility = Visibility.Collapsed;
    }

    private void ShowSettingsView()
    {
        SimulationView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Visible;
    }

    private SimulationSession CreateNewSession()
    {
        var session = SimulationSession.CreateBaseline();
        session.Preset = SessionPreset.Custom;
        session.Name = string.Format(
            CultureInfo.CurrentCulture,
            Localization.Text(AppLanguage.Current, Localization.NewSessionName),
            _sessions.Count + 1);
        session.Description = session.FormatLocalizedMetricSummary();
        return session;
    }

    private async Task RunSimulationAsync()
    {
        if (_isRunning || _activeSession is null)
        {
            return;
        }

        CommitActiveSessionFromForm();
        var session = _activeSession;
        var inputs = session.Session_CopyInputs();
        SetRunningState(true);

        try
        {
            var result = await Task.Run(() => SimulationEngine.Run(inputs));
            if (!session.Session_HasSameInputs(inputs)) return;
            session.ApplyResult(result);
            session.Description = session.FormatLocalizedMetricSummary();
            UpdateSessionNavigationItem(session);
        }
        catch (SimulationValidationException exception)
        {
            var field = Localization.ValidationFieldName(AppLanguage.Current, exception.Error);
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.InvalidParameters),
                string.Format(
                    CultureInfo.CurrentCulture,
                    Localization.Text(AppLanguage.Current, Localization.InvalidValueFormat),
                    field));
        }
        catch (Exception exception)
        {
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.InvalidParameters),
                exception.Message);
        }
        finally
        {
            SetRunningState(false);
            UpdateMetricValues(_activeSession);
            if (_activeSession is not null &&
                ReferenceEquals(_activeSession, session))
            {
                QueueRedrawChart();
            }
        }
    }

    private void SetRunningState(bool running)
    {
        _isRunning = running;
        RunButton.IsEnabled = !running;
        CompactRunButton.IsEnabled = !running;
        ParametersScrollViewer.IsEnabled = !running;
        RunProgressRing.IsActive = running;
        RunProgressRing.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        RunStatusDot.Visibility = running ? Visibility.Collapsed : Visibility.Visible;

        if (running)
        {
            RunStatusText.Text = Localization.Text(AppLanguage.Current, Localization.Running);
        }
        else if (_activeSession?.HasResult == true)
        {
            RunStatusText.Text = Localization.Text(AppLanguage.Current, Localization.Complete);
        }
        else
        {
            RunStatusText.Text = Localization.Text(AppLanguage.Current, Localization.ReadyToRun);
        }
    }

    private void QueueRedrawChart()
    {
        DispatcherQueue.TryEnqueue(RedrawChart);
    }

    private async void RunButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSimulationAsync();
    }

    private void NewSimulationButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning)
        {
            return;
        }

        CommitActiveSessionFromForm();
        var session = CreateNewSession();
        _sessions.Add(session);
        AddSessionNavigationItem(session);
        SelectSession(session, commitCurrent: false);
    }

    private void DuplicateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning || _activeSession is null)
        {
            return;
        }

        CommitActiveSessionFromForm();
        var duplicate = _activeSession.Duplicate();
        duplicate.Description = duplicate.FormatLocalizedMetricSummary();
        _sessions.Add(duplicate);
        AddSessionNavigationItem(duplicate);
        SelectSession(duplicate, commitCurrent: false);
    }

    private void BottlePresetComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFormEvents ||
            BottlePresetComboBox.SelectedItem is not BottlePresetOption option ||
            option.Preset == BottlePreset.Custom)
        {
            return;
        }

        var capacity = SimulationSession.GetBottleCapacity(option.Preset);
        if (capacity <= 0)
        {
            return;
        }

        _suppressFormEvents = true;
        try
        {
            BottleVolumeNumberBox.Value = capacity;
        }
        finally
        {
            _suppressFormEvents = false;
        }

        UpdateDerivedFormText();
        Session_RefreshEditedResult();
    }

    private void BottleCountNumberBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_suppressFormEvents)
        {
            return;
        }

        var connectors = _connectorRows.Select(row => row.Read()).ToList();
        _suppressFormEvents = true;
        try
        {
            RebuildConnectorRows(connectors);
            UpdateConnectorRowAccessibility();
        }
        finally
        {
            _suppressFormEvents = false;
        }
        Session_RefreshEditedResult();
    }

    private void BottleVolumeNumberBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_suppressFormEvents)
        {
            return;
        }

        _suppressFormEvents = true;
        try
        {
            BottlePresetComboBox.SelectedIndex = (int)BottlePreset.Custom;
        }
        finally
        {
            _suppressFormEvents = false;
        }

        UpdateDerivedFormText();
        Session_RefreshEditedResult();
    }

    private void GasComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_suppressFormEvents)
        {
            UpdateDerivedFormText();
            Session_RefreshEditedResult();
        }
    }

    private void MetricComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFormEvents || MetricComboBox.SelectedItem is not MetricOption option)
        {
            return;
        }

        _selectedMetric = option.Metric;
        UpdateMetricLabels();
        RedrawChart();
    }

    private void NavigationSelectionChanged(NavigationViewItem item)
    {
        if (string.Equals(item.Tag as string, "settings", StringComparison.Ordinal))
        {
            CommitActiveSessionFromForm();
            ShowSettingsView();
            return;
        }

        var session = FindSessionByNavigationTag(item.Tag);
        if (session is null)
        {
            return;
        }

        if (_activeSession is not null && !ReferenceEquals(_activeSession, session))
        {
            CommitActiveSessionFromForm();
        }

        _activeSession = session;
        ShowSimulationView();
        ApplySessionToForm(session);
        UpdateSessionHeader();
        UpdateMetricValues(session);
        RedrawChart();
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_selectionGuard || args.SelectedItem is not NavigationViewItem item)
        {
            return;
        }

        NavigationSelectionChanged(item);
    }

    private async void SessionContextRename_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item &&
            FindSessionByNavigationTag(item.Tag) is { } session)
        {
            await RenameSessionAsync(session);
        }
    }

    private async void SessionContextExport_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item &&
            FindSessionByNavigationTag(item.Tag) is { } session)
        {
            if (ReferenceEquals(_activeSession, session))
            {
                CommitActiveSessionFromForm();
            }

            await ExportSessionAsync(session);
        }
    }

    private async void SessionContextDelete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item &&
            FindSessionByNavigationTag(item.Tag) is { } session)
        {
            await DeleteSessionAsync(session);
        }
    }

    private async Task RenameSessionAsync(SimulationSession session)
    {
        if (_isRunning)
        {
            return;
        }

        var input = new TextBox
        {
            Text = session.Name,
            SelectionStart = session.Name.Length,
            MinWidth = 360
        };
        var dialog = new ContentDialog
        {
            XamlRoot = NavView.XamlRoot,
            Title = Localization.Text(AppLanguage.Current, Localization.RenameSession),
            Content = input,
            PrimaryButtonText = Localization.Text(AppLanguage.Current, Localization.Save),
            CloseButtonText = Localization.Text(AppLanguage.Current, Localization.Cancel),
            DefaultButton = ContentDialogButton.Primary
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        var newName = input.Text.Trim();
        if (string.IsNullOrWhiteSpace(newName))
        {
            return;
        }

        session.Name = newName;
        session.IsUserNamed = true;
        UpdateSessionNavigationItem(session);
        if (ReferenceEquals(_activeSession, session))
        {
            UpdateSessionHeader();
        }
    }

    private async Task DeleteSessionAsync(SimulationSession session)
    {
        if (_isRunning)
        {
            return;
        }

        if (_sessions.Count <= 1)
        {
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.DeleteSessionTitle),
                Localization.Text(AppLanguage.Current, Localization.LastSessionCannotClose));
            return;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = NavView.XamlRoot,
            Title = Localization.Text(AppLanguage.Current, Localization.DeleteSessionTitle),
            Content = string.Format(
                CultureInfo.CurrentCulture,
                Localization.Text(AppLanguage.Current, Localization.DeleteSessionMessageFormat),
                session.Name),
            PrimaryButtonText = Localization.Text(AppLanguage.Current, Localization.Delete),
            CloseButtonText = Localization.Text(AppLanguage.Current, Localization.Cancel),
            DefaultButton = ContentDialogButton.Close
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var index = _sessions.IndexOf(session);
        var item = FindSessionNavigationItem(session.Id);
        if (item is not null)
        {
            NavView.MenuItems.Remove(item);
        }

        _sessions.Remove(session);
        if (ReferenceEquals(_activeSession, session))
        {
            _activeSession = null;
            var next = _sessions[Math.Clamp(index, 0, _sessions.Count - 1)];
            SelectSession(next, commitCurrent: false);
        }
    }

    private async void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized ||
            _suppressFormEvents ||
            LanguageComboBox.SelectedItem is not LanguageOption option)
        {
            return;
        }

        CommitActiveSessionFromForm();
        AppLanguage.Current = option.Language;
        ApplyLanguage();
        SavedInfoBar.IsOpen = true;
        SavedInfoBar.Message = Localization.Text(AppLanguage.Current, Localization.Saved);
    }

    private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized || _suppressFormEvents)
        {
            return;
        }

        RootLayout.RequestedTheme = ThemeComboBox.SelectedIndex switch
        {
            1 => ElementTheme.Light,
            2 => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        SavedInfoBar.IsOpen = true;
        SavedInfoBar.Message = Localization.Text(AppLanguage.Current, Localization.Saved);
        RedrawChart();
    }

    private async void ExportCurrentButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeSession is null)
        {
            return;
        }

        CommitActiveSessionFromForm();
        await ExportSessionAsync(_activeSession);
    }

    private async void ExportAllButton_Click(object sender, RoutedEventArgs e)
    {
        CommitActiveSessionFromForm();
        await ExportAllSessionsAsync();
    }

    private async Task ExportSessionAsync(SimulationSession session)
    {
        try
        {
            var file = await PickSaveFileAsync(
                SanitizeFileName(session.Name),
                Localization.Text(AppLanguage.Current, Localization.ExportCurrent),
                ".csv");
            if (file is null)
            {
                return;
            }

            await FileIO.WriteTextAsync(
                file,
                SessionExport.BuildCsv(session),
                StorageUnicodeEncoding.Utf8);
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.Export),
                Localization.Text(AppLanguage.Current, Localization.ExportComplete));
        }
        catch (Exception exception)
        {
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.ExportFailed),
                exception.Message);
        }
    }

    private async Task ExportAllSessionsAsync()
    {
        try
        {
            var file = await PickSaveFileAsync(
                "water-rocket-sessions",
                Localization.Text(AppLanguage.Current, Localization.ExportAll),
                ".json");
            if (file is null)
            {
                return;
            }

            await FileIO.WriteTextAsync(
                file,
                SessionExport.BuildJson(_sessions, AppLanguage.Current),
                StorageUnicodeEncoding.Utf8);
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.Export),
                Localization.Text(AppLanguage.Current, Localization.ExportComplete));
        }
        catch (Exception exception)
        {
            await ShowMessageAsync(
                Localization.Text(AppLanguage.Current, Localization.ExportFailed),
                exception.Message);
        }
    }

    private async Task<StorageFile?> PickSaveFileAsync(string suggestedName, string choiceLabel, string extension)
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = suggestedName
        };
        picker.FileTypeChoices.Add(choiceLabel, [extension]);

        var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(this);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);
        return await picker.PickSaveFileAsync();
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var sanitized = new string(value.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "water-rocket" : sanitized.Trim();
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = NavView.XamlRoot,
            Title = title,
            Content = message,
            CloseButtonText = Localization.Text(AppLanguage.Current, Localization.Close)
        };
        await dialog.ShowAsync();
    }

    private void RedrawChart()
    {
        if (ChartCanvas is null || ChartCanvas.ActualWidth < 120 || ChartCanvas.ActualHeight < 100)
        {
            return;
        }

        ChartCanvas.Children.Clear();

        var width = ChartCanvas.ActualWidth;
        var height = ChartCanvas.ActualHeight;
        const double left = 58;
        const double right = 18;
        const double top = 16;
        const double bottom = 36;
        var plotWidth = Math.Max(1, width - left - right);
        var plotHeight = Math.Max(1, height - top - bottom);

        var secondaryBrush = GetBrush("TextFillColorSecondaryBrush", Color.FromArgb(255, 96, 96, 96));
        var tertiaryBrush = GetBrush("TextFillColorTertiaryBrush", Color.FromArgb(255, 140, 140, 140));
        var gridBrush = GetBrush("DividerStrokeColorDefaultBrush", Color.FromArgb(255, 225, 225, 225));
        var accentBrush = GetBrush("AccentFillColorDefaultBrush", Color.FromArgb(255, 0, 103, 192));
        var accentColor = (accentBrush as SolidColorBrush)?.Color ?? Color.FromArgb(255, 0, 103, 192);
        var areaBrush = new SolidColorBrush(accentColor) { Opacity = 0.12 };

        var series = _activeSession?.Series.TryGetValue(_selectedMetric, out var availableSeries) == true
            ? availableSeries
            : [];
        var times = _activeSession?.TimeSeconds ?? [];
        var indices = ChartSampling.Chart_SelectIndices(times, series, (int)Math.Ceiling(plotWidth));
        var maximumValue = indices.Count > 0 ? indices.Max(index => series[index]) : 0;
        var scaleMaximum = NiceMaximum(maximumValue);
        var maximumTime = indices.Count > 0 && times[indices[^1]] > 0 ? times[indices[^1]] : 1;

        for (var index = 0; index <= 4; index++)
        {
            var y = top + plotHeight * index / 4.0;
            ChartCanvas.Children.Add(new Line
            {
                X1 = left,
                X2 = width - right,
                Y1 = y,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1
            });

            var value = scaleMaximum * (1 - index / 4.0);
            var label = new TextBlock
            {
                Width = 49,
                FontSize = 10,
                Foreground = secondaryBrush,
                TextAlignment = TextAlignment.Right,
                Text = FormatAxis(value)
            };
            Canvas.SetLeft(label, 2);
            Canvas.SetTop(label, y - 8);
            ChartCanvas.Children.Add(label);
        }

        for (var index = 0; index <= 5; index++)
        {
            var x = left + plotWidth * index / 5.0;
            ChartCanvas.Children.Add(new Line
            {
                X1 = x,
                X2 = x,
                Y1 = top,
                Y2 = height - bottom,
                Stroke = gridBrush,
                StrokeThickness = 1
            });

            var time = maximumTime * index / 5.0;
            var label = new TextBlock
            {
                Width = 48,
                FontSize = 10,
                Foreground = secondaryBrush,
                TextAlignment = TextAlignment.Center,
                Text = time.ToString("0.00", CultureInfo.CurrentCulture)
            };
            Canvas.SetLeft(label, x - 24);
            Canvas.SetTop(label, height - bottom + 8);
            ChartCanvas.Children.Add(label);
        }

        var timeLabel = new TextBlock
        {
            FontSize = 10,
            Foreground = tertiaryBrush,
            Text = Localization.TimeAxisLabel(AppLanguage.Current)
        };
        Canvas.SetLeft(timeLabel, width - right - 64);
        Canvas.SetTop(timeLabel, height - 18);
        ChartCanvas.Children.Add(timeLabel);

        if (indices.Count < 2)
        {
            var emptyLabel = new TextBlock
            {
                FontSize = 13,
                Foreground = secondaryBrush,
                Text = Localization.Text(AppLanguage.Current, Localization.ReadyToRun)
            };
            Canvas.SetLeft(emptyLabel, left + plotWidth / 2 - 38);
            Canvas.SetTop(emptyLabel, top + plotHeight / 2 - 10);
            ChartCanvas.Children.Add(emptyLabel);
            return;
        }

        var points = new PointCollection();
        var areaPoints = new PointCollection
        {
            new(left, top + plotHeight)
        };
        var peakValue = double.MinValue;
        var peakX = left;
        var peakY = top + plotHeight;

        foreach (var index in indices)
        {
            AddChartPoint(index);
        }

        areaPoints.Add(new Windows.Foundation.Point(
            left + plotWidth,
            top + plotHeight));

        ChartCanvas.Children.Add(new Polygon
        {
            Points = areaPoints,
            Fill = areaBrush
        });

        ChartCanvas.Children.Add(new Polyline
        {
            Points = points,
            Stroke = accentBrush,
            StrokeThickness = 2.4,
            StrokeLineJoin = PenLineJoin.Round
        });

        if (peakValue > double.MinValue)
        {
            var marker = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = accentBrush
            };
            Canvas.SetLeft(marker, peakX - 3.5);
            Canvas.SetTop(marker, peakY - 3.5);
            ChartCanvas.Children.Add(marker);

            var peakLabel = new TextBlock
            {
                FontSize = 10,
                Foreground = secondaryBrush,
                Text = $"{FormatAxis(peakValue)} {Localization.MetricUnit(_selectedMetric)}"
            };
            Canvas.SetLeft(peakLabel, Math.Clamp(peakX + 8, left, Math.Max(left, width - 94)));
            Canvas.SetTop(peakLabel, Math.Max(top - 2, peakY - 18));
            ChartCanvas.Children.Add(peakLabel);
        }

        return;

        void AddChartPoint(int index)
        {
            var value = series[index];
            var time = times[index];
            var x = left + plotWidth * Math.Clamp(time / maximumTime, 0, 1);
            var y = top + plotHeight * (1 - Math.Clamp(value / scaleMaximum, 0, 1));
            points.Add(new Windows.Foundation.Point(x, y));
            areaPoints.Add(new Windows.Foundation.Point(x, y));

            if (value > peakValue)
            {
                peakValue = value;
                peakX = x;
                peakY = y;
            }
        }
    }

    private Brush GetBrush(string key, Color fallback)
    {
        if (Application.Current.Resources.TryGetValue(key, out var resource) && resource is Brush brush)
        {
            return brush;
        }

        return new SolidColorBrush(fallback);
    }

    private static double NiceMaximum(double value)
    {
        if (!double.IsFinite(value) || value <= 0)
        {
            return 1;
        }

        var exponent = Math.Floor(Math.Log10(value));
        var magnitude = Math.Pow(10, exponent);
        var fraction = value / magnitude;
        var niceFraction = fraction switch
        {
            <= 1 => 1,
            <= 2 => 2,
            <= 2.5 => 2.5,
            <= 5 => 5,
            _ => 10
        };
        return niceFraction * magnitude;
    }

    private static string FormatAxis(double value)
    {
        return value switch
        {
            >= 100 => value.ToString("0", CultureInfo.CurrentCulture),
            >= 10 => value.ToString("0.0", CultureInfo.CurrentCulture),
            >= 1 => value.ToString("0.00", CultureInfo.CurrentCulture),
            _ => value.ToString("0.000", CultureInfo.CurrentCulture)
        };
    }

    private void ChartCanvas_Loaded(object sender, RoutedEventArgs e)
    {
        RedrawChart();
    }

    private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RedrawChart();
    }
}
