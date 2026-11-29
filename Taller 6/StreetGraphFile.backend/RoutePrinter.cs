
using System.Globalization;

namespace StreetGraphFile.backend;

public static class RoutePrinter
{
    public static void Print(
        Graph<string> graph,
        IReadOnlyCollection<Package> packages,
        PlannedRoute route,
        bool showSegmentPaths = true)
    {
        if (graph == null) throw new ArgumentNullException(nameof(graph));
        if (packages == null) throw new ArgumentNullException(nameof(packages));
        if (route == null) throw new ArgumentNullException(nameof(route));

        var uniqueStreets = new HashSet<(string, string)>();
        int oneWayCount = 0;

        foreach (var edge in graph.Edges())
        {
            bool hasReverse = graph.HasEdge(edge.To, edge.From);
            if (!hasReverse)
            {
                uniqueStreets.Add((edge.From, edge.To));
                oneWayCount++;
            }
            else
            {
                var pair = string.CompareOrdinal(edge.From, edge.To) < 0
                    ? (edge.From, edge.To)
                    : (edge.To, edge.From);
                uniqueStreets.Add(pair);
            }
        }

        Console.WriteLine($"Posición inicial: {route.StartLocation}");
        Console.WriteLine($"Paquetes: {packages.Count}   Ubicaciones: {graph.VertexCount}   Calles: {uniqueStreets.Count} ({oneWayCount} de un solo sentido)");

        for (int i = 0; i < route.Stops.Count; i++)
        {
            string from = route.Origins[i];
            Stop stop = route.Stops[i];
            double dist = route.SegmentDistances[i];
            List<string> path = route.SegmentPaths[i];

            string actionsText = FormatActions(stop.Actions);
            string distFormatted = dist.ToString("0.##", CultureInfo.InvariantCulture);

            if (i == 0 && from == stop.Location && dist == 0)
            {
                Console.WriteLine($"{i + 1}. En {stop.Location}: {actionsText}.");
            }
            else
            {
                Console.WriteLine($"{i + 1}. Ir de {from} a {stop.Location} ({distFormatted} m): {actionsText}.");
                if (showSegmentPaths && path.Count > 0)
                {
                    Console.WriteLine($"      Camino: {string.Join(" -> ", path)}");
                }
            }
        }

        double totalKm = route.TotalDistance / 1000.0;
        Console.WriteLine("Todos los paquetes fueron recogidos y entregados.");
        Console.WriteLine($"Recorrido total: {totalKm.ToString("0.00", CultureInfo.InvariantCulture)} km");
    }

    private static string FormatActions(IReadOnlyList<PackageActionItem> actions)
    {
        var parts = new List<string>(actions.Count);
        foreach (var action in actions)
        {
            parts.Add(action.Type == StopType.Pickup
                ? $"recoger paquete {action.PackageId}"
                : $"entregar paquete {action.PackageId}");
        }

        if (parts.Count == 1)
            return parts[0];

        if (parts.Count == 2)
            return $"{parts[0]} y {parts[1]}";

        return string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[^1];
    }
}