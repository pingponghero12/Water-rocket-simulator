using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaterRocketSimulator;

internal static class SessionExport
{
    public static string BuildCsv(SimulationSession session)
    {
        var builder = new StringBuilder();
        AppendCsvRow(builder, "field", "value", "unit");
        AppendCsvRow(builder, "application", Localization.Text(AppLanguage.Current, Localization.AppTitle), string.Empty);
        AppendCsvRow(builder, "model_version", SimulationEngine.FormatModelVersion(), string.Empty);
        AppendCsvRow(builder, "exported_utc", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture), string.Empty);
        AppendCsvRow(builder, "session_id", session.Id, string.Empty);
        AppendCsvRow(builder, "session_name", session.Name, string.Empty);
        AppendCsvRow(builder, "has_result", session.HasResult ? "true" : "false", string.Empty);
        AppendCsvRow(builder, "gas", session.Gas, string.Empty);
        AppendCsvRow(builder, "pressure", Format(session.PressureBarAbsolute), "bar_absolute");
        AppendCsvRow(builder, "bottle_count", Format(session.BottleCount), "pcs");
        AppendCsvRow(builder, "bottle_volume", Format(session.BottleVolumeLiters), "L_per_bottle");
        AppendCsvRow(builder, "total_bottle_volume", Format(session.BottleCount * session.BottleVolumeLiters), "L");
        AppendCsvRow(builder, "water_fill", Format(session.WaterFillPercent), "%");
        AppendCsvRow(builder, "outlet_diameter", Format(session.OutletDiameterMm), "mm");
        AppendCsvRow(builder, "dry_mass", Format(session.DryMassKg), "kg");
        AppendCsvRow(builder, "water_temperature", Format(session.WaterTemperatureCelsius), "degC");
        AppendCsvRow(builder, "water_density", Format(session.WaterDensityKgM3), "kg/m3");
        AppendCsvRow(builder, "launch_angle_deg", Format(session.LaunchAngleDegrees), "deg");
        AppendCsvRow(builder, "drag_coefficient", Format(session.DragCoefficient), string.Empty);
        AppendCsvRow(builder, "frontal_area_cm2", Format(session.FrontalAreaCm2), "cm2");
        AppendCsvRow(builder, "liquid_discharge_coefficient", Format(session.LiquidDischargeCoefficient), string.Empty);
        AppendCsvRow(builder, "gas_discharge_coefficient", Format(session.GasDischargeCoefficient), string.Empty);
        AppendCsvRow(builder, "total_impulse", Format(session.TotalImpulseNs), "N_s");
        AppendCsvRow(builder, "burn_time", Format(session.BurnTimeSeconds), "s");
        AppendCsvRow(builder, "flight_time", Format(session.FlightTimeSeconds), "s");
        AppendCsvRow(builder, "max_speed", Format(session.MaxSpeedMs), "m/s");
        AppendCsvRow(builder, "apogee", Format(session.ApogeeMeters), "m");
        AppendCsvRow(builder, "range", Format(session.RangeMeters), "m");
        AppendCsvRow(builder, "drag_loss", Format(session.DragLossJoules), "J");
        AppendCsvRow(builder, "specific_impulse", Format(session.SpecificImpulseSeconds), "s");
        AppendCsvRow(builder, "ideal_delta_v", Format(session.DeltaVms), "m/s");
        AppendCsvRow(builder, "peak_thrust", Format(session.PeakThrustN), "N");
        AppendCsvRow(builder, "connector_volume", Format(session.ConnectorVolumeMl), "mL");
        AppendCsvRow(builder, "minimum_bottleneck_diameter", Format(session.BottleneckDiameterMm), "mm");
        AppendCsvRow(builder, "maximum_connector_pressure_drop", Format(session.MaxConnectorPressureDropBar), "bar");
        AppendCsvRow(builder, "propellant_mass", Format(session.PropellantMassKg), "kg");
        AppendCsvRow(builder, "initial_gas_volume", Format(session.InitialGasVolumeLiters), "L");
        AppendCsvRow(builder, "integration_steps", Format(session.IntegrationSteps), string.Empty);
        AppendCsvRow(builder, "model_assumptions", session.ModelAssumptions, string.Empty);

        for (var index = 0; index < session.Connectors.Count; index++)
        {
            var connector = session.Connectors[index];
            AppendCsvRow(
                builder,
                $"connector_{index + 1}_{index + 2}",
                $"ID={Format(connector.InnerDiameterMm)} mm; L={Format(connector.LengthMm)} mm; K={Format(connector.MinorLossCoefficient)}",
                string.Empty);
        }

        builder.AppendLine();
        AppendCsvRow(
            builder,
            "time_s",
            "thrust_N",
            "chamber_pressure_bar",
            "water_mass_kg",
            "acceleration_m_s2",
            "actual_speed_m_s",
            "connector_pressure_loss_bar",
            "altitude_m",
            "drag_N");

        for (var index = 0; index < session.TimeSeconds.Length; index++)
        {
            AppendCsvRow(
                builder,
                Format(session.TimeSeconds[index]),
                Format(GetSeriesValue(session, ChartMetric.Thrust, index)),
                Format(GetSeriesValue(session, ChartMetric.Pressure, index)),
                Format(GetSeriesValue(session, ChartMetric.WaterMass, index)),
                Format(GetSeriesValue(session, ChartMetric.Acceleration, index)),
                Format(GetSeriesValue(session, ChartMetric.Velocity, index)),
                Format(GetSeriesValue(session, ChartMetric.PressureLoss, index)),
                Format(GetSeriesValue(session, ChartMetric.Altitude, index)),
                Format(GetSeriesValue(session, ChartMetric.Drag, index)));
        }

        return builder.ToString();
    }

    public static string BuildJson(IEnumerable<SimulationSession> sessions, UiLanguage language)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
            Converters = { new JsonStringEnumConverter() }
        };

        var payload = new
        {
            application = Localization.Text(language, Localization.AppTitle),
            modelVersion = SimulationEngine.FormatModelVersion(),
            exportedUtc = DateTimeOffset.UtcNow,
            modelAssumptions =
                "Shared-plenum bottle bank; N bottles joined by exactly N-1 series connectors; " +
                "Darcy-Weisbach friction and minor losses; adiabatic isentropic gas expansion; " +
                "choked/subsonic nozzle flow; liquid Bernoulli discharge; gravity; ISA atmosphere; aerodynamic drag.",
            unmodeledEffects = new[]
            {
                "bottle elasticity",
                "leakage",
                "two-phase flow",
                "wind",
                "launcher dynamics",
                "tumbling",
                "structural safety"
            },
            sessions = sessions.Select(session => new
            {
                session.Id,
                session.Name,
                session.HasResult,
                session.Description,
                session.Preset,
                session.Gas,
                session.PressureBarAbsolute,
                session.BottlePreset,
                session.BottleCount,
                session.BottleVolumeLiters,
                session.OutletDiameterMm,
                session.WaterFillPercent,
                session.WaterTemperatureCelsius,
                session.DryMassKg,
                session.WaterDensityKgM3,
                session.LaunchAngleDegrees,
                session.DragCoefficient,
                session.FrontalAreaCm2,
                session.LiquidDischargeCoefficient,
                session.GasDischargeCoefficient,
                Connectors = session.Connectors.Select((connector, index) => new
                {
                    role = $"connector_{index + 1}_{index + 2}",
                    innerDiameterMm = connector.InnerDiameterMm,
                    lengthMm = connector.LengthMm,
                    minorLossCoefficient = connector.MinorLossCoefficient
                }),
                session.TotalImpulseNs,
                session.BurnTimeSeconds,
                session.FlightTimeSeconds,
                session.MaxSpeedMs,
                session.ApogeeMeters,
                session.RangeMeters,
                session.DragLossJoules,
                session.SpecificImpulseSeconds,
                session.DeltaVms,
                session.PeakThrustN,
                session.MaxConnectorPressureDropBar,
                session.ConnectorVolumeMl,
                session.BottleneckDiameterMm,
                session.PropellantMassKg,
                session.InitialGasVolumeLiters,
                session.SampleCount,
                session.IntegrationSteps,
                session.LastRunUtc,
                session.ModelAssumptions,
                session.TimeSeconds,
                Series = session.Series.ToDictionary(
                    pair => pair.Key.ToString(),
                    pair => pair.Value)
            }).ToArray()
        };

        return JsonSerializer.Serialize(payload, options);
    }

    private static double? GetSeriesValue(SimulationSession session, ChartMetric metric, int index)
    {
        return session.Series.TryGetValue(metric, out var values) && index >= 0 && index < values.Length
            ? values[index]
            : null;
    }

    private static string Format(double? value)
    {
        return value.HasValue
            ? value.Value.ToString("G17", CultureInfo.InvariantCulture)
            : string.Empty;
    }

    private static void AppendCsvRow(StringBuilder builder, params string[] values)
    {
        builder.AppendLine(string.Join(",", values.Select(EscapeCsv)));
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : text;
    }
}
