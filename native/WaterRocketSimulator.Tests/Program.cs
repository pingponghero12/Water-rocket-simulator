using WaterRocketSimulator;

internal static class Program
{
    private static int Main()
    {
        var failures = new List<string>();

        Run("topology N bottles uses N-1 connectors", TestTopology, failures);
        Run("four bottles use exactly three connector segments", TestFourBottleConnectorSegments, failures);
        Run("connector losses increase with a narrower bore", TestNarrowConnectorLoss, failures);
        Run("drag reduces apogee", TestDragReducesApogee, failures);
        Run("launch angle changes ballistic range", TestLaunchAngleRange, failures);
        Run("chart series stay aligned and finite", TestSeriesIntegrity, failures);
        Run("liquid depletion is recorded before the first gas step", Simulation_TestDepletion, failures);
        Run("pressure balance retains residual water", Simulation_TestEquilibrium, failures);
        Run("zero-loss connector agrees with the single-bottle solver", Simulation_TestZeroLoss, failures);
        Run("chart sampling preserves narrow extrema in time order", Chart_TestSampling, failures);
        Run("edited inputs can discard results before export", Session_TestEditedInputs, failures);
        Run("CSV exposes the complete telemetry header", TestCsvHeader, failures);
        Run("seven UI languages resolve required labels", TestLocalization, failures);

        if (failures.Count == 0)
        {
            Console.WriteLine("All model and export checks passed.");
            return 0;
        }

        foreach (var failure in failures)
        {
            Console.Error.WriteLine(failure);
        }

        return 1;
    }

    private static void TestTopology()
    {
        for (var bottleCount = 1; bottleCount <= 4; bottleCount++)
        {
            var session = CreateSession(bottleCount);
            session.Connectors = Enumerable
                .Range(0, bottleCount - 1)
                .Select(_ => CreateConnector(14, 80))
                .ToList();
            SimulationEngine.Run(session);
        }

        var invalid = CreateSession(4);
        invalid.Connectors = Enumerable.Range(0, 4)
            .Select(_ => CreateConnector(14, 80))
            .ToList();

        try
        {
            SimulationEngine.Run(invalid);
            throw new InvalidOperationException("Four connectors were incorrectly accepted for four bottles.");
        }
        catch (SimulationValidationException exception)
        {
            Check(exception.Error == SimulationInputError.ConnectorTopology,
                $"Expected ConnectorTopology, got {exception.Error}.");
        }
    }

    private static void TestFourBottleConnectorSegments()
    {
        var connectors = new List<ConnectorInput>
        {
            CreateConnector(16, 70),
            CreateConnector(12, 110),
            CreateConnector(9, 55)
        };
        var session = CreateSession(4);
        session.Connectors = connectors;

        var result = SimulationEngine.Run(session);
        var expectedVolumeMl = connectors.Sum(connector =>
            Math.PI * Math.Pow(connector.InnerDiameterMm / 2.0, 2) *
            connector.LengthMm / 1000.0);

        CheckClose(result.ConnectorVolumeMl, expectedVolumeMl, 1e-7,
            "Connector volume must count each physical connector exactly once.");
    }

    private static void TestNarrowConnectorLoss()
    {
        var wide = CreateSession(2);
        wide.Connectors = [CreateConnector(24, 100)];

        var narrow = CreateSession(2);
        narrow.Connectors = [CreateConnector(8, 100)];

        var wideResult = SimulationEngine.Run(wide);
        var narrowResult = SimulationEngine.Run(narrow);

        Check(narrowResult.MaxConnectorPressureDropBar > wideResult.MaxConnectorPressureDropBar,
            "A narrower connector must produce greater pressure loss.");
    }

    private static void TestDragReducesApogee()
    {
        var lowDrag = CreateSession(1);
        lowDrag.LaunchAngleDegrees = 90;
        lowDrag.DragCoefficient = 0.15;

        var highDrag = CreateSession(1);
        highDrag.LaunchAngleDegrees = 90;
        highDrag.DragCoefficient = 0.9;

        var lowDragResult = SimulationEngine.Run(lowDrag);
        var highDragResult = SimulationEngine.Run(highDrag);

        Check(highDragResult.ApogeeMeters < lowDragResult.ApogeeMeters,
            "Higher drag must reduce apogee.");
    }

    private static void TestLaunchAngleRange()
    {
        var fortyFive = CreateSession(1);
        fortyFive.LaunchAngleDegrees = 45;

        var eighty = CreateSession(1);
        eighty.LaunchAngleDegrees = 80;

        var fortyFiveResult = SimulationEngine.Run(fortyFive);
        var eightyResult = SimulationEngine.Run(eighty);

        Check(fortyFiveResult.RangeMeters > 0,
            "A 45 degree launch must produce a positive range.");
        Check(fortyFiveResult.RangeMeters > eightyResult.RangeMeters * 2,
            "A near-vertical launch should have substantially less range.");
    }

    private static void TestSeriesIntegrity()
    {
        var session = CreateSession(3);
        session.Connectors = [CreateConnector(14, 80), CreateConnector(12, 100)];
        var result = SimulationEngine.Run(session);
        var expectedMetrics = Enum.GetValues<ChartMetric>();

        Check(result.TimeSeconds.Length > 10, "The simulation should export a real time series.");
        Check(result.Series.Count == expectedMetrics.Length,
            "All eight chart metrics must be present.");

        foreach (var metric in expectedMetrics)
        {
            var series = result.Series[metric];
            Check(series.Length == result.TimeSeconds.Length,
                $"{metric} length does not match the time series.");
            Check(series.All(double.IsFinite),
                $"{metric} contains a non-finite value.");
        }
    }

    private static void Simulation_TestDepletion()
    {
        var session = CreateSession(1);
        // Use a small inventory so the boundary falls inside the very first integration step.
        session.BottleVolumeLiters = 0.1;
        session.WaterFillPercent = 1;
        session.OutletDiameterMm = 30;
        var result = SimulationEngine.Run(session);
        var times = result.TimeSeconds;
        Check(times[0] == 0 && times[1] > 0 && times[1] < 0.0002, "Missing fractional boundary step.");
        Check(result.Series[ChartMetric.WaterMass][0] > 0 && result.Series[ChartMetric.WaterMass][1] == 0,
            "The second sample must be exactly at liquid depletion.");
        var expectedBar = session.PressureBarAbsolute * Math.Pow(1 - session.WaterFillPercent / 100, 1.4);
        CheckClose(result.Series[ChartMetric.Pressure][1], expectedBar, 1e-10,
            "Gas discharge must not advance the pressure at the liquid boundary.");
        Check(times.Zip(times.Skip(1), (a, b) => a < b).All(increasing => increasing),
            "Boundary samples must not duplicate or reorder timestamps.");
        Check(times.Any(time => Math.Abs(time - 0.004) < 1e-12), "Phase changes shifted the regular sample grid.");
    }

    private static void Simulation_TestEquilibrium()
    {
        var session = CreateSession(1);
        session.PressureBarAbsolute = 1.1;
        session.WaterFillPercent = 90;
        session.DryMassKg = 100;
        var result = SimulationEngine.Run(session);
        var volume = session.BottleVolumeLiters / 1000;
        var gasVolume = volume * (1 - session.WaterFillPercent / 100);
        var equilibriumVolume = gasVolume * Math.Pow(session.PressureBarAbsolute / 1.01325, 1 / 1.4);
        var residualMass = (volume - equilibriumVolume) * session.WaterDensityKgM3;
        CheckClose(result.Series[ChartMetric.WaterMass][^1], residualMass, 1e-12,
            "Water discharge continued past pressure balance.");
        CheckClose(result.Series[ChartMetric.Pressure][^1], 1.01325, 1e-12, "Incorrect terminal pressure.");
        Check(result.FlightTimeSeconds == 0 && result.Series[ChartMetric.Altitude].All(h => h == 0),
            "This stationary case should end on the ground.");
    }

    private static void Simulation_TestZeroLoss()
    {
        var single = CreateSession(1);
        var pair = CreateSession(2);
        pair.BottleVolumeLiters = single.BottleVolumeLiters / 2;
        pair.Connectors = [new ConnectorInput { LengthMm = 0, MinorLossCoefficient = 0 }];
        var direct = SimulationEngine.Run(single);
        var iterative = SimulationEngine.Run(pair);
        CheckClose(direct.TotalImpulseNs, iterative.TotalImpulseNs, 1e-9, "Zero-loss impulse mismatch.");
        CheckClose(direct.BurnTimeSeconds, iterative.BurnTimeSeconds, 1e-9, "Zero-loss duration mismatch.");
        CheckClose(direct.FlightTimeSeconds, iterative.FlightTimeSeconds, 1e-9, "Zero-loss flight time mismatch.");
    }

    private static void Chart_TestSampling()
    {
        var times = Enumerable.Range(0, 10000).Select(i => i / 100.0).ToArray();
        var values = new double[times.Length];
        values[1233] = 8;
        values[1235] = -3;
        values[4121] = -4;
        values[4123] = 9;
        values[8000] = double.NaN;
        var indices = ChartSampling.Chart_SelectIndices(times, values, 10);
        Check(indices.Contains(1233) && indices.Contains(1235) && indices.Contains(4121) && indices.Contains(4123),
            "One-sample spikes and dips must survive in either order.");
        Check(indices[0] == 0 && indices[^1] == times.Length - 1 && indices.Count <= 22,
            "Expected both endpoints and at most two additional samples per column.");
        Check(indices.SequenceEqual(indices.Distinct().Order()) && !indices.Contains(8000),
            "Indices must remain ordered, unique and finite.");
        Check(ChartSampling.Chart_SelectIndices([0, 1], [double.NaN], 1).Count == 0,
            "No valid paired sample should yield an empty chart.");
        Check(ChartSampling.Chart_SelectIndices([0, 1], [7], 1).SequenceEqual([0]),
            "A single paired sample should remain available.");
    }

    private static void Session_TestEditedInputs()
    {
        var session = CreateSession(2);
        session.Connectors.Add(CreateConnector(14, 80));
        var inputs = session.Session_CopyInputs();
        session.ApplyResult(SimulationEngine.Run(inputs));
        var copy = session.Duplicate();
        Check(copy.HasResult && copy.Session_HasSameInputs(inputs), "Duplicating a run lost its inputs or results.");
        session.Name = "Renamed run";
        Check(session.Session_HasSameInputs(inputs), "Renaming a run must keep its telemetry.");
        session.Connectors[0].LengthMm += 1;
        Check(!session.Session_HasSameInputs(inputs), "Editing a connector altered the worker snapshot.");
        session.ApplyResult(null);
        Check(!session.HasResult && session.TimeSeconds.Length == 0 && session.LastRunUtc is null,
            "Clearing a run must also clear its samples and timestamp.");
        Check(SessionExport.BuildCsv(session).Contains("has_result,false,", StringComparison.Ordinal),
            "CSV must distinguish an uncomputed session from a computed zero.");
        Check(copy.HasResult && copy.TotalImpulseNs > 0, "Clearing a run affected its duplicate.");
    }

    private static void TestCsvHeader()
    {
        var session = CreateSession(2);
        session.Connectors = [CreateConnector(14, 80)];
        session.ApplyResult(SimulationEngine.Run(session));

        const string expectedHeader =
            "time_s,thrust_N,chamber_pressure_bar,water_mass_kg," +
            "acceleration_m_s2,actual_speed_m_s,connector_pressure_loss_bar," +
            "altitude_m,drag_N";
        var csv = SessionExport.BuildCsv(session);

        Check(csv.Contains(expectedHeader, StringComparison.Ordinal),
            "CSV telemetry header is incomplete.");
    }

    private static void TestLocalization()
    {
        var keys = new[]
        {
            Localization.AppTitle,
            Localization.NewSimulation,
            Localization.Run,
            Localization.Connectors,
            Localization.LaunchAngle,
            Localization.DragCoefficientCd,
            Localization.FrontalArea,
            Localization.Apogee,
            Localization.Range,
            Localization.Settings,
            Localization.ExportCurrent
        };

        foreach (var language in Enum.GetValues<UiLanguage>())
        {
            foreach (var key in keys)
            {
                var text = Localization.Text(language, key);
                Check(!string.IsNullOrWhiteSpace(text) && text != key,
                    $"{language} is missing localization key {key}.");
            }
        }
    }

    private static SimulationSession CreateSession(int bottleCount)
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"Test {bottleCount} bottle(s)",
            BottleCount = bottleCount,
            BottleVolumeLiters = 2,
            PressureBarAbsolute = 8,
            WaterFillPercent = 35,
            WaterTemperatureCelsius = 20,
            DryMassKg = 0.25,
            WaterDensityKgM3 = 998,
            OutletDiameterMm = 9,
            LaunchAngleDegrees = 90,
            DragCoefficient = 0.45,
            FrontalAreaCm2 = 86.6,
            LiquidDischargeCoefficient = 0.92,
            GasDischargeCoefficient = 0.90,
            Connectors = []
        };
    }

    private static ConnectorInput CreateConnector(double diameterMm, double lengthMm)
    {
        return new ConnectorInput
        {
            InnerDiameterMm = diameterMm,
            LengthMm = lengthMm,
            MinorLossCoefficient = 0.08
        };
    }

    private static void Run(string name, Action test, ICollection<string> failures)
    {
        try
        {
            test();
            Console.WriteLine($"PASS: {name}");
        }
        catch (Exception exception)
        {
            failures.Add($"FAIL: {name}: {exception.Message}");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void CheckClose(double actual, double expected, double tolerance, string message)
    {
        Check(Math.Abs(actual - expected) <= tolerance,
            $"{message} Actual={actual:R}, expected={expected:R}.");
    }
}
