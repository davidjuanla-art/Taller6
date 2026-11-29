
namespace StreetGraphFile.backend;

public sealed class ShortestPathResult<T> where T : notnull
{
    public T Start { get; }
    public IReadOnlyDictionary<T, double> Distances { get; }
    public IReadOnlyDictionary<T, T> Previous { get; }

    public ShortestPathResult(
        T start,
        Dictionary<T, double> distances,
        Dictionary<T, T> previous)
    {
        Start = start;
        Distances = distances;
        Previous = previous;
    }

    public double? GetDistance(T goal)
    {
        return Distances.TryGetValue(goal, out double dist) ? dist : null;
    }

  
    public List<T> GetPath(T goal)
    {
        List<T> path = new();

        if (!Distances.ContainsKey(goal))
            return path;

        T current = goal;
        while (!current.Equals(Start))
        {
            path.Add(current);
            if (!Previous.TryGetValue(current, out T? prev))
                return new List<T>();
            current = prev;
        }

        path.Add(Start);
        path.Reverse();
        return path;
    }
}

public static class ShortestPaths
{

    public static ShortestPathResult<T> Dijkstra<T>(Graph<T> graph, T start) where T : notnull
    {
        if (graph == null)
            throw new ArgumentNullException(nameof(graph));

        if (!graph.ContainsVertex(start))
            throw new KeyNotFoundException($"El vértice inicial '{start}' no existe en el grafo.");

        Dictionary<T, double> distances = new()
        {
            [start] = 0
        };

        Dictionary<T, T> previous = new();
        HashSet<T> visited = new();
        PriorityQueue<T, double> pq = new();

        pq.Enqueue(start, 0);

        while (pq.Count > 0)
        {
            pq.TryDequeue(out T? current, out double currentDist);
            if (current == null) continue;

            if (!visited.Add(current))
                continue;

            foreach (Edge<T> edge in graph.EdgesFrom(current))
            {
                if (edge.Weight < 0 || !double.IsFinite(edge.Weight))
                    throw new InvalidOperationException($"Dijkstra requires finite non-negative weights; received {edge.Weight} on {edge}");

                T next = edge.To;
                if (visited.Contains(next))
                    continue;

                double newDist = currentDist + edge.Weight;

                if (!distances.TryGetValue(next, out double knownDist) || newDist < knownDist)
                {
                    distances[next] = newDist;
                    previous[next] = current;
                    pq.Enqueue(next, newDist);
                }
            }
        }

        return new ShortestPathResult<T>(start, distances, previous);
    }
}