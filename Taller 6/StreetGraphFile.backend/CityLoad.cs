using System;
using System.Globalization;
using System.IO;
using StreetGraphFile.backend;

namespace Backend;

/// <summary>
/// Loads a street graph from a plain text file:
///   from,to,weight,OneWay|TwoWay
///   vertex   (a single token declares an isolated vertex)
/// Blank lines and lines starting with '#' are ignored.
/// </summary>
public static class GraphFile
{
    public static Graph<string> Load(string path)
    {
        Graph<string> graph = new(directed: true);
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);

            if (parts.Length == 1)
            {
                if (string.IsNullOrWhiteSpace(parts[0]))
                    throw new FormatException($"Line {lineNumber}: empty vertex.");

                graph.AddVertex(parts[0]);
                continue;
            }

            if (parts.Length != 4)
                throw new FormatException($"Line {lineNumber}: expected 'from,to,weight,OneWay|TwoWay', got '{line}'.");

            string from = parts[0];
            string to = parts[1];

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
                throw new FormatException($"Line {lineNumber}: empty vertex name.");

            if (from == to)
                throw new FormatException($"Line {lineNumber}: self-loop is not allowed.");

            if (!double.TryParse(
                    parts[2],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double weight) ||
                !double.IsFinite(weight) ||
                weight <= 0)
            {
                throw new FormatException($"Line {lineNumber}: '{parts[2]}' is not a valid positive weight.");
            }

            string direction = parts[3];

            if (direction.Equals("OneWay", StringComparison.OrdinalIgnoreCase))
            {
                if (graph.HasEdge(from, to))
                    throw new FormatException($"Line {lineNumber}: duplicate street '{from} -> {to}'.");

                graph.AddEdge(from, to, weight);
            }
            else if (direction.Equals("TwoWay", StringComparison.OrdinalIgnoreCase))
            {
                if (graph.HasEdge(from, to) || graph.HasEdge(to, from))
                    throw new FormatException($"Line {lineNumber}: duplicate street between '{from}' and '{to}'.");

                graph.AddEdge(from, to, weight);
                graph.AddEdge(to, from, weight);
            }
            else
            {
                throw new FormatException($"Line {lineNumber}: invalid direction '{direction}' (expected OneWay or TwoWay).");
            }
        }

        return graph;
    }
}

