using QueuingSimulator.Core.Distributions;

namespace QueuingSimulator.Core.Models;

public enum QueueModel
{
    MM1,
    MG1,
    GG1,
    MMc,
    MGc,
    GGc,
}

public enum ModelFamily { MM, MG, GG }

public static class QueueModelExtensions
{
    public static string DisplayName(this QueueModel m) => m switch
    {
        QueueModel.MM1 => "M/M/1",
        QueueModel.MG1 => "M/G/1",
        QueueModel.GG1 => "G/G/1",
        QueueModel.MMc => "M/M/c",
        QueueModel.MGc => "M/G/c",
        QueueModel.GGc => "G/G/c",
        _ => m.ToString(),
    };

    public static bool IsSingleServer(this QueueModel m) =>
        m is QueueModel.MM1 or QueueModel.MG1 or QueueModel.GG1;

    /// <summary>Single-server models are enabled only when c = 1; multi-server only when c &gt; 1.</summary>
    public static bool IsEnabledFor(this QueueModel m, int servers) =>
        m.IsSingleServer() ? servers == 1 : servers > 1;

    public static ModelFamily Family(this QueueModel m) => m switch
    {
        QueueModel.MM1 or QueueModel.MMc => ModelFamily.MM,
        QueueModel.MG1 or QueueModel.MGc => ModelFamily.MG,
        _ => ModelFamily.GG,
    };

    /// <summary>The model of the same family appropriate for the given server count.</summary>
    public static QueueModel ForServers(this ModelFamily f, int servers) => (f, servers == 1) switch
    {
        (ModelFamily.MM, true) => QueueModel.MM1,
        (ModelFamily.MG, true) => QueueModel.MG1,
        (ModelFamily.GG, true) => QueueModel.GG1,
        (ModelFamily.MM, false) => QueueModel.MMc,
        (ModelFamily.MG, false) => QueueModel.MGc,
        _ => QueueModel.GGc,
    };

    /// <summary>Arrival must be Markovian for M/x/x models; anything for G/x/x.</summary>
    public static bool AllowsArrival(this QueueModel m, DistributionType d) =>
        m.Family() == ModelFamily.GG || d.IsMarkovian();

    /// <summary>Service must be Markovian for x/M/x models; anything for x/G/x.</summary>
    public static bool AllowsService(this QueueModel m, DistributionType d) =>
        m.Family() != ModelFamily.MM || d.IsMarkovian();
}
