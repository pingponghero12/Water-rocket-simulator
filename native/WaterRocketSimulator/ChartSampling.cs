namespace WaterRocketSimulator;

internal static class ChartSampling
{
    // Samples arrive in time order. Preserve both extrema in each screen column,
    // including their original order when the maximum precedes the minimum.
    public static List<int> Chart_SelectIndices(double[] times, double[] values, int columns)
    {
        var selected = new List<int>();
        var count = Math.Min(times.Length, values.Length);
        var last = count - 1;
        while (last >= 0 && !(double.IsFinite(times[last]) && double.IsFinite(values[last])))
        {
            last--;
        }

        if (last < 0 || columns < 1)
        {
            return selected;
        }

        var first = 0;
        while (!double.IsFinite(times[first]) || !double.IsFinite(values[first]))
        {
            first++;
        }

        var duration = times[last] - times[first];
        var currentColumn = 0;
        var minimum = first;
        var maximum = first;
        selected.Add(first);
        for (var i = first + 1; i <= last; i++)
        {
            if (!double.IsFinite(times[i]) || !double.IsFinite(values[i]))
            {
                continue;
            }

            var fraction = duration > 0 ? Math.Clamp((times[i] - times[first]) / duration, 0, 1) : 0;
            var column = Math.Min(columns - 1, (int)(fraction * columns));
            if (column != currentColumn)
            {
                AppendExtrema();
                currentColumn = column;
                minimum = maximum = i;
            }
            else
            {
                if (values[i] < values[minimum]) minimum = i;
                if (values[i] > values[maximum]) maximum = i;
            }
        }

        AppendExtrema();
        if (selected[^1] != last) selected.Add(last);
        return selected;

        void AppendExtrema()
        {
            var earlier = Math.Min(minimum, maximum);
            var later = Math.Max(minimum, maximum);
            if (selected[^1] < earlier) selected.Add(earlier);
            if (selected[^1] < later) selected.Add(later);
        }
    }
}
