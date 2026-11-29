using System.Globalization;

namespace StreetGraphFile.backend;

public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string>? cityGraph = null)
    {
        string resolvedPath = CityFile.ResolvePath(path);
        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Packages file not found: '{path}'.", path);

        Dictionary<int, (string? Pickup, string? Delivery, int PickupLine, int DeliveryLine)> grouped = new();
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(resolvedPath))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
                throw new FormatException($"Line {lineNumber}: invalid format '{line}'. Expected 'location,action,packageNumber'.");

            string location = parts[0];
            string action = parts[1];
            string idText = parts[2];

            if (string.IsNullOrWhiteSpace(location))
                throw new FormatException($"Line {lineNumber}: location cannot be empty..");

            if (cityGraph != null && !cityGraph.ContainsVertex(location))
                throw new FormatException($"Line {lineNumber}: location '{location}' does not exist in the map.");

            if (!int.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id <= 0)
                throw new FormatException($"Line {lineNumber}: package number '{idText}' must be an integer greater than 0.");

            grouped.TryGetValue(id, out var entry);

            if (action.Equals("Pickup", StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Pickup != null)
                    throw new FormatException($"Line {lineNumber}: package {id} already has a pickup location (line {entry.PickupLine}).");

                entry.Pickup = location;
                entry.PickupLine = lineNumber;
            }
            else if (action.Equals("Delivery", StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Delivery != null)
                    throw new FormatException($"Line {lineNumber}: package {id} already has a delivery location (line {entry.DeliveryLine}).");

                entry.Delivery = location;
                entry.DeliveryLine = lineNumber;
            }
            else
            {
                throw new FormatException($"Line {lineNumber}: action '{action}' is invalid (must be 'Pickup' or 'Delivery').");
            }

            grouped[id] = entry;
        }

        if (grouped.Count == 0)
            throw new FormatException($"The file '{path}' does not contain any valid packages.");

        List<Package> packages = new(grouped.Count);
        foreach (var (id, entry) in grouped.OrderBy(kvp => kvp.Key))
        {
            if (entry.Pickup == null)
                throw new FormatException($"Package {id}: missing pickup line (Pickup).");

            if (entry.Delivery == null)
                throw new FormatException($"Package {id}: missing delivery line (Delivery).");

            packages.Add(new Package(id, entry.Pickup, entry.Delivery));
        }

        return packages;
    }
}