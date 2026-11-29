
using System.Globalization;

namespace StreetGraphFile.backend;

public static class CityFile
{
    public static Graph<string> Load(string path)
    {
        string resolvedPath = ResolvePath(path);
        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Map file not found: '{path}'.", path);

        Graph<string> graph = new(directed: true);
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(resolvedPath))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 4)
                throw new FormatException($"Line {lineNumber}: invalid format '{line}'. Expected 'from,to,distance,OneWay|TwoWay'.");

            string from = parts[0];
            string to = parts[1];
            string distText = parts[2];
            string direction = parts[3];

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
                throw new FormatException($"Line {lineNumber}: location name cannot be empty.");

            if (from == to)
                throw new FormatException($"Line {lineNumber}: self-loops are not allowed for location '{from}'.");

            if (!double.TryParse(distText, NumberStyles.Float, CultureInfo.InvariantCulture, out double distance) ||
                !double.IsFinite(distance) || distance <= 0)
                throw new FormatException($"Line {lineNumber}: distance '{distText}' must be a positive number.");

            if (direction.Equals("OneWay", StringComparison.OrdinalIgnoreCase))
            {
                if (graph.HasEdge(from, to))
                    throw new FormatException($"Line {lineNumber}: street '{from},{to}' has already been declared.");

                graph.AddEdge(from, to, distance);
            }
            else if (direction.Equals("TwoWay", StringComparison.OrdinalIgnoreCase))
            {
                if (graph.HasEdge(from, to) || graph.HasEdge(to, from))
                    throw new FormatException($"Line {lineNumber}: the street between '{from}' and '{to}' already exists (it is considered a duplicate if it appears in either direction).");

                graph.AddEdge(from, to, distance);
                graph.AddEdge(to, from, distance);
            }
            else
            {
                throw new FormatException($"Line {lineNumber}: direction '{direction}' is invalid (must be 'OneWay' or 'TwoWay').");
            }
        }

        if (graph.VertexCount == 0)
            throw new FormatException($"The file '{path}' does not contain any valid streets.");

        return graph;
    }

    internal static string ResolvePath(string path)
    {
        if (Path.IsPathRooted(path) || File.Exists(path))
            return path;

        string candidate = Path.Combine(AppContext.BaseDirectory, path);
        return File.Exists(candidate) ? candidate : path;
    }
}