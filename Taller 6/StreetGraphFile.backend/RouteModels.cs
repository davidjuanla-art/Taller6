namespace StreetGraphFile.backend;

public enum StopType
{
    Pickup,
    Delivery
}

public readonly record struct PackageActionItem(StopType Type, int PackageId);

public sealed class Stop
{
    public string Location { get; }
    public List<PackageActionItem> Actions { get; }

    public Stop(string location, IEnumerable<PackageActionItem> actions)
    {
        Location = location;
        Actions = new List<PackageActionItem>(actions);
    }
}

public sealed class PlannedRoute
{
    public string StartLocation { get; }
    public List<Stop> Stops { get; }
    public List<string> Origins { get; }
    public List<double> SegmentDistances { get; }
    public List<List<string>> SegmentPaths { get; }
    public double TotalDistance { get; }

    public PlannedRoute(
        string startLocation,
        List<Stop> stops,
        List<string> origins,
        List<double> segmentDistances,
        List<List<string>> segmentPaths,
        double totalDistance)
    {
        StartLocation = startLocation;
        Stops = stops;
        Origins = origins;
        SegmentDistances = segmentDistances;
        SegmentPaths = segmentPaths;
        TotalDistance = totalDistance;
    }
}