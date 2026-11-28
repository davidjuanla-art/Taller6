using System;
using System.Collections.Generic;
using System.IO;
using StreetGraphFile.backend;

namespace Backend;

public enum PackageAction
{
    Pickup,
    Delivery
}

public readonly record struct PackageTask(string Location, PackageAction Action, string PackageId)
{
    public override string ToString() => $"{PackageId}: {Action} at {Location}";
}

public static class PackageFile
{
    public static List<PackageTask> Load(string path, Graph<string>? cityGraph = null)
    {
        List<PackageTask> tasks = new();
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
                throw new FormatException($"Line {lineNumber}: expected 3 fields (location,action,package), got '{line}'.");

            string location = parts[0];
            string actionText = parts[1];
            string packageId = parts[2];

            if (string.IsNullOrWhiteSpace(location))
                throw new FormatException($"Line {lineNumber}: empty location.");

            if (!Enum.TryParse<PackageAction>(actionText, ignoreCase: true, out PackageAction action))
                throw new FormatException($"Line {lineNumber}: invalid action '{actionText}' (expected Pickup or Delivery).");

            if (string.IsNullOrWhiteSpace(packageId))
                throw new FormatException($"Line {lineNumber}: empty package id.");

            if (cityGraph != null && !cityGraph.ContainsVertex(location))
                throw new FormatException($"Line {lineNumber}: location '{location}' does not exist in city graph.");

            tasks.Add(new PackageTask(location, action, packageId));
        }

        return tasks;
    }
}
