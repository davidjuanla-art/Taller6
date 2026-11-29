using System.Collections.Generic;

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