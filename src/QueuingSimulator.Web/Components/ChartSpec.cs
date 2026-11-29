namespace QueuingSimulator.Web.Components;

public sealed record ChartPoint(double X, double Y);

public sealed record ChartDataset(
    string Label,
    IReadOnlyList<ChartPoint> Data,
    string Color,
    bool Stepped = false,
    bool ShowLine = true,
    bool Fill = false);

public sealed record RefLine(double Y, string Label);

public sealed record ChartSpec(
    string XLabel,
    string YLabel,
    IReadOnlyList<ChartDataset> Datasets,
    RefLine? RefLine = null,
    bool IntegerY = false);
