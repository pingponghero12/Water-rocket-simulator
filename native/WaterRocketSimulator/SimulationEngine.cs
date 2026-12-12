using System.Globalization;

namespace WaterRocketSimulator;

internal enum SimulationInputError
{
    Pressure,
    BottleCount,
    BottleVolume,
    WaterFill,
    Temperature,
    DryMass,
    WaterDensity,
    OutletDiameter,
    DischargeCoefficient,
    Gas,
    LaunchAngle,
    DragCoefficient,
    FrontalArea,
    ConnectorTopology,
    ConnectorDiameter,
    ConnectorLength,
    ConnectorLoss,
    NoGasVolume,
    Timeout
}

internal sealed class SimulationValidationException : Exception
{
    public SimulationValidationException(SimulationInputError error)
        : base(error.ToString())
    {
        Error = error;
    }

    public SimulationInputError Error { get; }
}

internal sealed class SimulationRunResult
{
    public required double[] TimeSeconds { get; init; }

    public required IReadOnlyDictionary<ChartMetric, double[]> Series { get; init; }

    public double TotalImpulseNs { get; init; }

    public double BurnTimeSeconds { get; init; }

    public double FlightTimeSeconds { get; init; }

    public double ApogeeMeters { get; init; }

    public double RangeMeters { get; init; }

    public double MaxSpeedMs { get; init; }

    public double DragLossJoules { get; init; }

    public double SpecificImpulseSeconds { get; init; }

    public double DeltaVms { get; init; }

    public double PeakThrustN { get; init; }

    public double MaxConnectorPressureDropBar { get; init; }

    public double ConnectorVolumeMl { get; init; }

    public double BottleneckDiameterMm { get; init; }

    public double PropellantMassKg { get; init; }

    public double InitialGasVolumeLiters { get; init; }

    public int IntegrationSteps { get; init; }

    public string ModelAssumptions { get; init; } = string.Empty;
}

internal static class SimulationEngine
{
    private const double StandardGravity = 9.80665;
    private const double SeaLevelPressurePa = 101_325.0;
    private const double SeaLevelTemperatureK = 288.15;
    private const double TemperatureLapseRateKPerM = 0.0065;
    private const double StandardAtmospherePressureExponent = 5.25588;
    private const double AirSpecificGasConstant = 287.05;
    private const double TimeStepSeconds = 0.0002;
    private const double RecordIntervalSeconds = 0.004;
    private const double MaximumSimulationSeconds = 300.0;
    private const double ConnectorRoughnessM = 0.000005;

    private enum FlightPhase
    {
        LiquidDischarge,
        GasDischarge,
        Coast
    }

    private sealed record GasProperties(double Gamma, double SpecificGasConstant, double ViscosityPaS);

    private readonly record struct FlowResult(
        double MassFlowKgS,
        double ExitVelocityMs,
        double ExitPressurePa,
        double PressureLossPa);

    private readonly record struct Atmosphere(double DensityKgM3, double TemperatureK, double PressurePa);

    private sealed record ConnectorSegment(double DiameterM, double LengthM, double MinorLossCoefficient)
    {
        public double AreaM2 => Math.PI * DiameterM * DiameterM / 4.0;
    }

    private static readonly IReadOnlyDictionary<string, GasProperties> Gases =
        new Dictionary<string, GasProperties>
        {
            ["Air"] = new(1.4, 287.0, 0.0000181),
            ["Hydrogen"] = new(1.41, 4124.0, 0.0000088),
            ["Nitrogen"] = new(1.4, 297.0, 0.0000176)
        };

    public static SimulationRunResult Run(SimulationSession session)
    {
        ValidateSession(session);

        var gas = Gases[session.Gas];
        var bottleVolumeM3 = session.BottleCount * session.BottleVolumeLiters / 1000.0;
        var waterVolumeM3 = bottleVolumeM3 * session.WaterFillPercent / 100.0;
        var connectors = ExpandConnectors(session.Connectors);
        var connectorVolumeM3 = connectors.Sum(segment =>
            segment.AreaM2 * segment.LengthM);
        var initialGasVolumeM3 = bottleVolumeM3 - waterVolumeM3 + connectorVolumeM3;

        if (initialGasVolumeM3 <= 1e-10)
        {
            throw new SimulationValidationException(SimulationInputError.NoGasVolume);
        }

        var outletDiameterM = session.OutletDiameterMm / 1000.0;
        var outletAreaM2 = Math.PI * outletDiameterM * outletDiameterM / 4.0;
        var liquidEffectiveAreaM2 = outletAreaM2 * session.LiquidDischargeCoefficient;
        var gasEffectiveAreaM2 = outletAreaM2 * session.GasDischargeCoefficient;
        var bottleneckDiameterMm = Math.Min(
            session.OutletDiameterMm,
            connectors.Count == 0
                ? session.OutletDiameterMm
                : connectors.Min(segment => segment.DiameterM * 1000.0));

        var pressurePa = session.PressureBarAbsolute * 100_000.0;
        var initialTemperatureK = session.WaterTemperatureCelsius + 273.15;
        var initialGasMassKg = pressurePa * initialGasVolumeM3 /
            (gas.SpecificGasConstant * initialTemperatureK);
        var waterMassKg = waterVolumeM3 * session.WaterDensityKgM3;
        var propellantMassKg = waterMassKg + initialGasMassKg;

        var isentropicConstant = pressurePa * Math.Pow(initialGasVolumeM3, gas.Gamma);
        var fullGasVolumeM3 = bottleVolumeM3 + connectorVolumeM3;
        var equilibriumVolumeM3 = initialGasVolumeM3 * Math.Pow(pressurePa / SeaLevelPressurePa, 1.0 / gas.Gamma);
        var residualWaterM3 = Math.Max(0, fullGasVolumeM3 - equilibriumVolumeM3);
        var residualGasKg = initialGasMassKg * (fullGasVolumeM3 / equilibriumVolumeM3);
        var currentGasVolumeM3 = initialGasVolumeM3;
        var currentWaterVolumeM3 = waterVolumeM3;
        var remainingGasMassKg = initialGasMassKg;
        var temperatureK = initialTemperatureK;
        var phase = FlightPhase.LiquidDischarge;
        var phasePressurePa = pressurePa;

        var timeSeconds = 0.0;
        var burnTimeSeconds = 0.0;
        var flightTimeSeconds = 0.0;
        var totalImpulseNs = 0.0;
        var deltaVms = 0.0;
        var peakThrustN = 0.0;
        var maximumLossPa = 0.0;
        var apogeeMeters = 0.0;
        var rangeMeters = 0.0;
        var maxSpeedMs = 0.0;
        var dragLossJoules = 0.0;
        var integrationSteps = 0;

        var xMeters = 0.0;
        var altitudeMeters = 0.0;
        var velocityXMs = 0.0;
        var velocityYMs = 0.0;
        var hasLiftedOff = false;
        var hasLanded = false;

        var launchAngleRadians = session.LaunchAngleDegrees * Math.PI / 180.0;
        var frontalAreaM2 = session.FrontalAreaCm2 / 10_000.0;
        var waterViscosityPaS = WaterDynamicViscosity(
            session.WaterTemperatureCelsius,
            session.WaterDensityKgM3);

        var timeSeries = new List<double>(4096);
        var thrustSeries = new List<double>(4096);
        var pressureSeries = new List<double>(4096);
        var waterMassSeries = new List<double>(4096);
        var accelerationSeries = new List<double>(4096);
        var velocitySeries = new List<double>(4096);
        var pressureLossSeries = new List<double>(4096);
        var altitudeSeries = new List<double>(4096);
        var dragSeries = new List<double>(4096);

        void AddSample(double thrustN, double pressureLossPa, double elapsedSeconds)
        {
            var vehicleMassKg = VehicleMassKg();
            var speedMs = Math.Sqrt(velocityXMs * velocityXMs + velocityYMs * velocityYMs);
            var atmosphere = StandardAtmosphere(Math.Max(0, altitudeMeters));
            var dragForceN = AerodynamicDrag(speedMs, atmosphere.DensityKgM3, frontalAreaM2, session.DragCoefficient);
            var dragX = speedMs > 1e-12
                ? dragForceN * velocityXMs / speedMs
                : 0.0;
            var dragY = speedMs > 1e-12
                ? dragForceN * velocityYMs / speedMs
                : 0.0;
            var accelerationX = (thrustN * Math.Cos(launchAngleRadians) - dragX) / vehicleMassKg;
            var accelerationY = (thrustN * Math.Sin(launchAngleRadians) - dragY) / vehicleMassKg -
                StandardGravity;
            var accelerationMagnitude = Math.Sqrt(
                accelerationX * accelerationX + accelerationY * accelerationY);

            timeSeries.Add(FiniteOr(elapsedSeconds, 0));
            thrustSeries.Add(FiniteOr(Math.Max(0, thrustN), 0));
            pressureSeries.Add(FiniteOr(Math.Max(SeaLevelPressurePa, phasePressurePa) / 100_000.0, 1.01325));
            waterMassSeries.Add(FiniteOr(currentWaterVolumeM3 * session.WaterDensityKgM3, 0));
            accelerationSeries.Add(FiniteOr(accelerationMagnitude, 0));
            velocitySeries.Add(FiniteOr(speedMs, 0));
            pressureLossSeries.Add(FiniteOr(Math.Max(0, pressureLossPa) / 100_000.0, 0));
            altitudeSeries.Add(FiniteOr(Math.Max(0, altitudeMeters), 0));
            dragSeries.Add(FiniteOr(Math.Max(0, dragForceN), 0));
        }

        double VehicleMassKg()
        {
            return Math.Max(
                1e-6,
                session.DryMassKg +
                currentWaterVolumeM3 * session.WaterDensityKgM3 +
                remainingGasMassKg);
        }

        AddSample(0, 0, 0);
        var recordNumber = 1;

        while (timeSeconds < MaximumSimulationSeconds)
        {
            var nextRecordSeconds = recordNumber * RecordIntervalSeconds;
            var stepSeconds = Math.Min(TimeStepSeconds, nextRecordSeconds - timeSeconds);
            var phaseAtStart = phase;
            var previousWaterVolumeM3 = currentWaterVolumeM3;
            var previousGasMassKg = remainingGasMassKg;
            var previousPressurePa = phasePressurePa;
            var thrustN = 0.0;
            var pressureLossPa = 0.0;
            var hasPropulsiveFlow = false;

            if (phase == FlightPhase.LiquidDischarge)
            {
                var flow = SolveLiquidFlow(
                    phasePressurePa, liquidEffectiveAreaM2, connectors,
                    session.WaterDensityKgM3, waterViscosityPaS);
                if (flow.MassFlowKgS > 1e-10 && flow.ExitVelocityMs > 0)
                {
                    thrustN = flow.MassFlowKgS * flow.ExitVelocityMs;
                    pressureLossPa = flow.PressureLossPa;
                    hasPropulsiveFlow = true;

                    var volumeFlowM3S = flow.MassFlowKgS / session.WaterDensityKgM3;
                    var timeToBoundary = (currentWaterVolumeM3 - residualWaterM3) / volumeFlowM3S;
                    if (timeToBoundary <= stepSeconds)
                    {
                        stepSeconds = timeToBoundary;
                        currentWaterVolumeM3 = residualWaterM3;
                        phase = residualWaterM3 > 0 ? FlightPhase.Coast : FlightPhase.GasDischarge;
                    }
                    else
                    {
                        currentWaterVolumeM3 -= volumeFlowM3S * stepSeconds;
                    }

                    currentGasVolumeM3 = fullGasVolumeM3 - currentWaterVolumeM3;
                    phasePressurePa = isentropicConstant / Math.Pow(currentGasVolumeM3, gas.Gamma);
                    temperatureK = phasePressurePa * currentGasVolumeM3 /
                        (initialGasMassKg * gas.SpecificGasConstant);
                }
                else
                {
                    phase = FlightPhase.Coast;
                }
            }
            else if (phase == FlightPhase.GasDischarge)
            {
                var flow = SolveGasFlow(
                    phasePressurePa, temperatureK, gasEffectiveAreaM2, connectors, gas);
                if (flow.MassFlowKgS > 1e-12 && remainingGasMassKg > residualGasKg)
                {
                    var pressureThrustN = gasEffectiveAreaM2 * (flow.ExitPressurePa - SeaLevelPressurePa);
                    thrustN = Math.Max(0, flow.MassFlowKgS * flow.ExitVelocityMs + pressureThrustN);
                    pressureLossPa = flow.PressureLossPa;
                    hasPropulsiveFlow = true;

                    var timeToBoundary = (remainingGasMassKg - residualGasKg) / flow.MassFlowKgS;
                    if (timeToBoundary <= stepSeconds)
                    {
                        stepSeconds = timeToBoundary;
                        remainingGasMassKg = residualGasKg;
                        phasePressurePa = SeaLevelPressurePa;
                        phase = FlightPhase.Coast;
                    }
                    else
                    {
                        remainingGasMassKg -= flow.MassFlowKgS * stepSeconds;
                        phasePressurePa *= Math.Pow(remainingGasMassKg / previousGasMassKg, gas.Gamma);
                    }

                    temperatureK = phasePressurePa * currentGasVolumeM3 /
                        (remainingGasMassKg * gas.SpecificGasConstant);
                }
                else
                {
                    phase = FlightPhase.Coast;
                }
            }

            var currentMassKg = VehicleMassKg();
            var speedBeforeStepMs = Math.Sqrt(
                velocityXMs * velocityXMs + velocityYMs * velocityYMs);
            var atmosphere = StandardAtmosphere(Math.Max(0, altitudeMeters));
            var currentDragN = AerodynamicDrag(
                speedBeforeStepMs,
                atmosphere.DensityKgM3,
                frontalAreaM2,
                session.DragCoefficient);
            var dragX = speedBeforeStepMs > 1e-12
                ? currentDragN * velocityXMs / speedBeforeStepMs
                : 0.0;
            var dragY = speedBeforeStepMs > 1e-12
                ? currentDragN * velocityYMs / speedBeforeStepMs
                : 0.0;
            var accelerationX = (thrustN * Math.Cos(launchAngleRadians) - dragX) /
                currentMassKg;
            var accelerationY = (thrustN * Math.Sin(launchAngleRadians) - dragY) /
                currentMassKg - StandardGravity;

            var previousTimeSeconds = timeSeconds;
            var previousXMeters = xMeters;
            var previousAltitudeMeters = altitudeMeters;

            var previousVelocityXMs = velocityXMs;
            var previousVelocityYMs = velocityYMs;
            if (!hasLiftedOff && accelerationY <= 0)
            {
                velocityXMs = 0;
                velocityYMs = 0;
                xMeters = 0;
                altitudeMeters = 0;
            }
            else
            {
                if (!hasLiftedOff)
                {
                    hasLiftedOff = true;
                }

                velocityXMs += accelerationX * stepSeconds;
                velocityYMs += accelerationY * stepSeconds;
                xMeters += velocityXMs * stepSeconds;
                altitudeMeters += velocityYMs * stepSeconds;
            }

            timeSeconds += stepSeconds;
            integrationSteps++;

            if (hasLiftedOff && altitudeMeters <= 0 && velocityYMs <= 0)
            {
                var denominator = previousAltitudeMeters - altitudeMeters;
                var landingFraction = previousAltitudeMeters > 0 && denominator > 1e-12
                    ? Math.Clamp(previousAltitudeMeters / denominator, 0, 1)
                    : 1.0;
                stepSeconds *= landingFraction;
                timeSeconds = previousTimeSeconds + stepSeconds;
                velocityXMs = previousVelocityXMs + accelerationX * stepSeconds;
                velocityYMs = previousVelocityYMs + accelerationY * stepSeconds;
                xMeters = previousXMeters + (xMeters - previousXMeters) * landingFraction;
                altitudeMeters = 0;
                hasLanded = true;
                if (hasPropulsiveFlow && landingFraction < 1)
                {
                    // End the material balance at the same instant as the flight trace.
                    currentWaterVolumeM3 = previousWaterVolumeM3 +
                        (currentWaterVolumeM3 - previousWaterVolumeM3) * landingFraction;
                    remainingGasMassKg = previousGasMassKg +
                        (remainingGasMassKg - previousGasMassKg) * landingFraction;
                    currentGasVolumeM3 = fullGasVolumeM3 - currentWaterVolumeM3;
                    phasePressurePa = phaseAtStart == FlightPhase.LiquidDischarge
                        ? isentropicConstant / Math.Pow(currentGasVolumeM3, gas.Gamma)
                        : previousPressurePa * Math.Pow(remainingGasMassKg / previousGasMassKg, gas.Gamma);
                    currentMassKg = VehicleMassKg();
                }
            }

            var speedAfterStepMs = Math.Sqrt(
                velocityXMs * velocityXMs + velocityYMs * velocityYMs);
            maxSpeedMs = Math.Max(maxSpeedMs, speedAfterStepMs);
            apogeeMeters = Math.Max(apogeeMeters, altitudeMeters);
            rangeMeters = Math.Max(rangeMeters, xMeters);
            dragLossJoules += currentDragN * speedBeforeStepMs * stepSeconds;

            if (hasPropulsiveFlow && thrustN > 0)
            {
                totalImpulseNs += thrustN * stepSeconds;
                deltaVms += thrustN / currentMassKg * stepSeconds;
                peakThrustN = Math.Max(peakThrustN, thrustN);
                maximumLossPa = Math.Max(maximumLossPa, pressureLossPa);
                burnTimeSeconds = timeSeconds;
            }

            // Keep the regular sample grid independent of extra phase-boundary samples.
            var reachedRecordTime = timeSeconds >= nextRecordSeconds - 1e-12;
            if (reachedRecordTime)
            {
                recordNumber++;
            }
            if ((reachedRecordTime || phase != phaseAtStart || hasLanded) && timeSeconds > timeSeries[^1])
            {
                AddSample(thrustN, pressureLossPa, timeSeconds);
            }

            if (hasLanded)
            {
                flightTimeSeconds = timeSeconds;
                break;
            }

            if (!hasLiftedOff && phase == FlightPhase.Coast)
            {
                break;
            }
        }

        if (timeSeconds >= MaximumSimulationSeconds && !hasLanded)
        {
            throw new SimulationValidationException(SimulationInputError.Timeout);
        }

        if (timeSeries[^1] < timeSeconds)
        {
            AddSample(0, 0, timeSeconds);
        }

        if (!hasLanded)
        {
            flightTimeSeconds = hasLiftedOff ? timeSeconds : 0;
        }

        var specificImpulseSeconds = propellantMassKg > 0
            ? totalImpulseNs / (propellantMassKg * StandardGravity)
            : 0;

        return new SimulationRunResult
        {
            TimeSeconds = timeSeries.ToArray(),
            Series = new Dictionary<ChartMetric, double[]>
            {
                [ChartMetric.Thrust] = thrustSeries.ToArray(),
                [ChartMetric.Pressure] = pressureSeries.ToArray(),
                [ChartMetric.WaterMass] = waterMassSeries.ToArray(),
                [ChartMetric.Acceleration] = accelerationSeries.ToArray(),
                [ChartMetric.Velocity] = velocitySeries.ToArray(),
                [ChartMetric.PressureLoss] = pressureLossSeries.ToArray(),
                [ChartMetric.Altitude] = altitudeSeries.ToArray(),
                [ChartMetric.Drag] = dragSeries.ToArray()
            },
            TotalImpulseNs = FiniteOr(totalImpulseNs, 0),
            BurnTimeSeconds = FiniteOr(burnTimeSeconds, 0),
            FlightTimeSeconds = FiniteOr(flightTimeSeconds, 0),
            ApogeeMeters = FiniteOr(apogeeMeters, 0),
            RangeMeters = FiniteOr(rangeMeters, 0),
            MaxSpeedMs = FiniteOr(maxSpeedMs, 0),
            DragLossJoules = FiniteOr(dragLossJoules, 0),
            SpecificImpulseSeconds = FiniteOr(specificImpulseSeconds, 0),
            DeltaVms = FiniteOr(deltaVms, 0),
            PeakThrustN = FiniteOr(peakThrustN, 0),
            MaxConnectorPressureDropBar = FiniteOr(maximumLossPa / 100_000.0, 0),
            ConnectorVolumeMl = FiniteOr(connectorVolumeM3 * 1_000_000.0, 0),
            BottleneckDiameterMm = FiniteOr(bottleneckDiameterMm, 0),
            PropellantMassKg = FiniteOr(propellantMassKg, 0),
            InitialGasVolumeLiters = FiniteOr(initialGasVolumeM3 * 1000.0, 0),
            IntegrationSteps = integrationSteps,
            ModelAssumptions =
                $"Engineering estimate, model {FormatModelVersion()}: shared gas plenum across the bottle bank; " +
                "exactly BottleCount-1 series connector segments; Darcy-Weisbach friction and minor losses; " +
                "adiabatic blowdown; choked/subsonic nozzle flow; standard troposphere; gravity; " +
                "quadratic aerodynamic drag; full two-dimensional ascent, coast and descent to ground. " +
                "Not modeled: bottle elasticity, leakage, two-phase mixture, wind, launcher dynamics, " +
                "tumbling, or structural safety."
        };
    }

    private static void ValidateSession(SimulationSession session)
    {
        if (!Gases.ContainsKey(session.Gas))
        {
            throw new SimulationValidationException(SimulationInputError.Gas);
        }

        if (!double.IsFinite(session.PressureBarAbsolute) ||
            session.PressureBarAbsolute <= 1.05 ||
            session.PressureBarAbsolute > 40)
        {
            throw new SimulationValidationException(SimulationInputError.Pressure);
        }

        if (session.BottleCount is < 1 or > 20)
        {
            throw new SimulationValidationException(SimulationInputError.BottleCount);
        }

        if (session.Connectors.Count != session.BottleCount - 1)
        {
            throw new SimulationValidationException(SimulationInputError.ConnectorTopology);
        }

        if (!double.IsFinite(session.BottleVolumeLiters) ||
            session.BottleVolumeLiters is < 0.1 or > 10)
        {
            throw new SimulationValidationException(SimulationInputError.BottleVolume);
        }

        if (!double.IsFinite(session.WaterFillPercent) ||
            session.WaterFillPercent is < 1 or > 95)
        {
            throw new SimulationValidationException(SimulationInputError.WaterFill);
        }

        if (!double.IsFinite(session.WaterTemperatureCelsius) ||
            session.WaterTemperatureCelsius is < -5 or > 95)
        {
            throw new SimulationValidationException(SimulationInputError.Temperature);
        }

        if (!double.IsFinite(session.DryMassKg) ||
            session.DryMassKg is < 0.01 or > 100)
        {
            throw new SimulationValidationException(SimulationInputError.DryMass);
        }

        if (!double.IsFinite(session.WaterDensityKgM3) ||
            session.WaterDensityKgM3 is < 800 or > 1200)
        {
            throw new SimulationValidationException(SimulationInputError.WaterDensity);
        }

        if (!double.IsFinite(session.OutletDiameterMm) ||
            session.OutletDiameterMm is < 0.5 or > 50)
        {
            throw new SimulationValidationException(SimulationInputError.OutletDiameter);
        }

        if (!double.IsFinite(session.LiquidDischargeCoefficient) ||
            !double.IsFinite(session.GasDischargeCoefficient) ||
            session.LiquidDischargeCoefficient is < 0.1 or > 1 ||
            session.GasDischargeCoefficient is < 0.1 or > 1)
        {
            throw new SimulationValidationException(SimulationInputError.DischargeCoefficient);
        }

        if (!double.IsFinite(session.LaunchAngleDegrees) ||
            session.LaunchAngleDegrees is < 0 or > 90)
        {
            throw new SimulationValidationException(SimulationInputError.LaunchAngle);
        }

        if (!double.IsFinite(session.DragCoefficient) ||
            session.DragCoefficient is < 0 or > 3)
        {
            throw new SimulationValidationException(SimulationInputError.DragCoefficient);
        }

        if (!double.IsFinite(session.FrontalAreaCm2) ||
            session.FrontalAreaCm2 is < 0.01 or > 10_000)
        {
            throw new SimulationValidationException(SimulationInputError.FrontalArea);
        }

        foreach (var connector in session.Connectors)
        {
            if (!double.IsFinite(connector.InnerDiameterMm) ||
                connector.InnerDiameterMm is < 0.5 or > 100)
            {
                throw new SimulationValidationException(SimulationInputError.ConnectorDiameter);
            }

            if (!double.IsFinite(connector.LengthMm) ||
                connector.LengthMm is < 0 or > 2000)
            {
                throw new SimulationValidationException(SimulationInputError.ConnectorLength);
            }

            if (!double.IsFinite(connector.MinorLossCoefficient) ||
                connector.MinorLossCoefficient is < 0 or > 50)
            {
                throw new SimulationValidationException(SimulationInputError.ConnectorLoss);
            }
        }
    }

    private static List<ConnectorSegment> ExpandConnectors(IEnumerable<ConnectorInput> connectors)
    {
        return connectors
            .Select(connector => new ConnectorSegment(
                connector.InnerDiameterMm / 1000.0,
                connector.LengthMm / 1000.0,
                connector.MinorLossCoefficient))
            .ToList();
    }

    private static double AerodynamicDrag(
        double speedMs,
        double densityKgM3,
        double frontalAreaM2,
        double dragCoefficient)
    {
        if (speedMs <= 1e-12)
        {
            return 0;
        }

        return 0.5 * densityKgM3 * dragCoefficient * frontalAreaM2 * speedMs * speedMs;
    }

    private static Atmosphere StandardAtmosphere(double altitudeMeters)
    {
        var altitude = Math.Clamp(altitudeMeters, 0, 11_000);
        var temperatureK = Math.Max(
            1,
            SeaLevelTemperatureK - TemperatureLapseRateKPerM * altitude);
        var pressurePa = SeaLevelPressurePa * Math.Pow(
            temperatureK / SeaLevelTemperatureK,
            StandardAtmospherePressureExponent);
        var densityKgM3 = pressurePa / (AirSpecificGasConstant * temperatureK);

        return new Atmosphere(
            FiniteOr(Math.Max(0, densityKgM3), 1.225),
            temperatureK,
            Math.Max(0, pressurePa));
    }

    private static FlowResult SolveLiquidFlow(
        double chamberPressurePa,
        double effectiveOutletAreaM2,
        IReadOnlyList<ConnectorSegment> connectors,
        double waterDensityKgM3,
        double waterViscosityPaS)
    {
        var availablePressurePa = chamberPressurePa - SeaLevelPressurePa;
        if (availablePressurePa <= 0)
        {
            return new FlowResult(0, 0, SeaLevelPressurePa, 0);
        }

        var maximumFlowKgS = effectiveOutletAreaM2 *
            Math.Sqrt(2.0 * waterDensityKgM3 * availablePressurePa);
        if (connectors.Count == 0)
        {
            var velocityMs = maximumFlowKgS / (waterDensityKgM3 * effectiveOutletAreaM2);
            return new FlowResult(maximumFlowKgS, velocityMs, SeaLevelPressurePa, 0);
        }

        var low = 0.0;
        var high = Math.Max(0.0, maximumFlowKgS);

        for (var i = 0; i < 48; i++)
        {
            var candidate = 0.5 * (low + high);
            var lossPa = LiquidPressureLoss(
                candidate,
                connectors,
                waterDensityKgM3,
                waterViscosityPaS);
            var nozzlePressurePa = chamberPressurePa - lossPa;
            var requiredFlowKgS = nozzlePressurePa > SeaLevelPressurePa
                ? effectiveOutletAreaM2 * Math.Sqrt(
                    2.0 * waterDensityKgM3 * (nozzlePressurePa - SeaLevelPressurePa))
                : 0;

            if (requiredFlowKgS > candidate)
            {
                low = candidate;
            }
            else
            {
                high = candidate;
            }
        }

        var massFlowKgS = 0.5 * (low + high);
        var pressureLoss = LiquidPressureLoss(
            massFlowKgS,
            connectors,
            waterDensityKgM3,
            waterViscosityPaS);
        var exitVelocity = effectiveOutletAreaM2 > 1e-12
            ? massFlowKgS / (waterDensityKgM3 * effectiveOutletAreaM2)
            : 0;

        return new FlowResult(
            FiniteOr(Math.Max(0, massFlowKgS), 0),
            FiniteOr(Math.Max(0, exitVelocity), 0),
            SeaLevelPressurePa,
            FiniteOr(Math.Max(0, pressureLoss), 0));
    }

    private static double LiquidPressureLoss(
        double massFlowKgS,
        IReadOnlyList<ConnectorSegment> connectors,
        double densityKgM3,
        double dynamicViscosityPaS)
    {
        var lossPa = 0.0;
        foreach (var connector in connectors)
        {
            if (connector.AreaM2 <= 0)
            {
                continue;
            }

            var velocity = massFlowKgS / (densityKgM3 * connector.AreaM2);
            var reynolds = densityKgM3 * velocity * connector.DiameterM /
                Math.Max(1e-12, dynamicViscosityPaS);
            var frictionFactor = FrictionFactor(reynolds, connector.DiameterM);
            var resistance = frictionFactor * connector.LengthM /
                Math.Max(1e-9, connector.DiameterM) +
                connector.MinorLossCoefficient;
            lossPa += resistance *
                densityKgM3 * velocity * velocity / 2.0;
        }

        return lossPa;
    }

    private static FlowResult SolveGasFlow(
        double chamberPressurePa,
        double stagnationTemperatureK,
        double effectiveOutletAreaM2,
        IReadOnlyList<ConnectorSegment> connectors,
        GasProperties gas)
    {
        if (chamberPressurePa <= SeaLevelPressurePa)
        {
            return new FlowResult(0, 0, SeaLevelPressurePa, 0);
        }

        if (connectors.Count == 0)
        {
            return GasNozzleFlow(chamberPressurePa, stagnationTemperatureK, effectiveOutletAreaM2, gas);
        }

        var lowPressurePa = SeaLevelPressurePa;
        var highPressurePa = chamberPressurePa;

        for (var i = 0; i < 52; i++)
        {
            var nozzlePressurePa = 0.5 * (lowPressurePa + highPressurePa);
            var flow = GasNozzleFlow(
                nozzlePressurePa,
                stagnationTemperatureK,
                effectiveOutletAreaM2,
                gas);
            var pressureLossPa = GasPressureLoss(
                flow.MassFlowKgS,
                chamberPressurePa,
                nozzlePressurePa,
                stagnationTemperatureK,
                connectors,
                gas);
            var residual = chamberPressurePa - pressureLossPa - nozzlePressurePa;

            if (residual > 0)
            {
                lowPressurePa = nozzlePressurePa;
            }
            else
            {
                highPressurePa = nozzlePressurePa;
            }
        }

        var solvedNozzlePressurePa = 0.5 * (lowPressurePa + highPressurePa);
        var solvedFlow = GasNozzleFlow(
            solvedNozzlePressurePa,
            stagnationTemperatureK,
            effectiveOutletAreaM2,
            gas);
        var solvedLossPa = GasPressureLoss(
            solvedFlow.MassFlowKgS,
            chamberPressurePa,
            solvedNozzlePressurePa,
            stagnationTemperatureK,
            connectors,
            gas);

        return new FlowResult(
            FiniteOr(Math.Max(0, solvedFlow.MassFlowKgS), 0),
            FiniteOr(Math.Max(0, solvedFlow.ExitVelocityMs), 0),
            FiniteOr(solvedFlow.ExitPressurePa, SeaLevelPressurePa),
            FiniteOr(Math.Max(0, solvedLossPa), 0));
    }

    private static FlowResult GasNozzleFlow(
        double totalPressurePa,
        double totalTemperatureK,
        double effectiveAreaM2,
        GasProperties gas)
    {
        if (totalPressurePa <= SeaLevelPressurePa ||
            totalTemperatureK <= 0 ||
            effectiveAreaM2 <= 0)
        {
            return new FlowResult(0, 0, SeaLevelPressurePa, 0);
        }

        var gamma = gas.Gamma;
        var pressureRatio = SeaLevelPressurePa / totalPressurePa;
        var criticalRatio = Math.Pow(
            2.0 / (gamma + 1.0),
            gamma / (gamma - 1.0));
        double mach;
        double exitPressurePa;

        if (pressureRatio <= criticalRatio)
        {
            mach = 1.0;
            exitPressurePa = totalPressurePa * criticalRatio;
        }
        else
        {
            var term = Math.Pow(pressureRatio, -(gamma - 1.0) / gamma) - 1.0;
            mach = Math.Sqrt(Math.Max(0, 2.0 / (gamma - 1.0) * term));
            exitPressurePa = SeaLevelPressurePa;
        }

        var stagnationFactor = 1.0 + 0.5 * (gamma - 1.0) * mach * mach;
        var exitTemperatureK = totalTemperatureK / stagnationFactor;
        var exitVelocityMs = mach * Math.Sqrt(
            gamma * gas.SpecificGasConstant * exitTemperatureK);
        var massFlux = effectiveAreaM2 * totalPressurePa /
            Math.Sqrt(totalTemperatureK) *
            Math.Sqrt(gamma / gas.SpecificGasConstant) * mach *
            Math.Pow(
                stagnationFactor,
                -(gamma + 1.0) / (2.0 * (gamma - 1.0)));

        return new FlowResult(massFlux, exitVelocityMs, exitPressurePa, 0);
    }

    private static double GasPressureLoss(
        double massFlowKgS,
        double chamberPressurePa,
        double nozzlePressurePa,
        double temperatureK,
        IReadOnlyList<ConnectorSegment> connectors,
        GasProperties gas)
    {
        var averagePressurePa = Math.Max(
            SeaLevelPressurePa,
            0.5 * (chamberPressurePa + nozzlePressurePa));
        var averageDensityKgM3 = averagePressurePa /
            (gas.SpecificGasConstant * Math.Max(1.0, temperatureK));
        var lossPa = 0.0;

        foreach (var connector in connectors)
        {
            if (connector.AreaM2 <= 0)
            {
                continue;
            }

            var velocity = massFlowKgS / (averageDensityKgM3 * connector.AreaM2);
            var reynolds = averageDensityKgM3 * velocity * connector.DiameterM /
                Math.Max(1e-12, gas.ViscosityPaS);
            var frictionFactor = FrictionFactor(reynolds, connector.DiameterM);
            var resistance = frictionFactor * connector.LengthM /
                Math.Max(1e-9, connector.DiameterM) +
                connector.MinorLossCoefficient;
            lossPa += resistance *
                averageDensityKgM3 * velocity * velocity / 2.0;
        }

        return lossPa;
    }

    private static double FrictionFactor(double reynolds, double diameterM)
    {
        if (reynolds <= 1e-9)
        {
            return 0;
        }

        if (reynolds < 2300)
        {
            return 64.0 / reynolds;
        }

        var relativeRoughness = ConnectorRoughnessM / Math.Max(1e-6, diameterM);
        var argument = relativeRoughness / 3.7 +
            5.74 / Math.Pow(reynolds, 0.9);
        var denominator = Math.Log10(Math.Max(1e-12, argument));
        return 0.25 / (denominator * denominator);
    }

    private static double WaterDynamicViscosity(double temperatureCelsius, double densityKgM3)
    {
        // Vogel-type correlation for liquid water, scaled for the supplied density.
        var baseViscosity = 0.00002414 * Math.Pow(
            10,
            247.8 / (temperatureCelsius + 133.15));
        return Math.Max(1e-6, baseViscosity * densityKgM3 / 998.0);
    }

    private static double FiniteOr(double value, double fallback)
    {
        return double.IsFinite(value) ? value : fallback;
    }

    public static string FormatModelVersion()
    {
        return "3.1";
    }
}
