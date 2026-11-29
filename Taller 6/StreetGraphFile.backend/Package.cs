namespace StreetGraphFile.backend;

public sealed record Package
{
    public int Id { get; }
    public string Pickup { get; }
    public string Delivery { get; }

    public Package(int id, string pickup, string delivery)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id), "Package number must be greater than zero.");
        if (string.IsNullOrWhiteSpace(pickup))
            throw new ArgumentException("Pickup location cannot be empty..", nameof(pickup));
        if (string.IsNullOrWhiteSpace(delivery))
            throw new ArgumentException("Delivery location cannot be empty.", nameof(delivery));

        Id = id;
        Pickup = pickup.Trim();
        Delivery = delivery.Trim();
    }

    public override string ToString() => $"paackage {Id}: {Pickup} -> {Delivery}";
}