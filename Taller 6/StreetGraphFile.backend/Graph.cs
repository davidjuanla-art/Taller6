namespace StreetGraphFile.backend;

public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adjacency = new();

    public bool IsDirected { get; }
    public int EdgeCount { get; private set; }

    public Graph(bool directed = false)
    {
        IsDirected = directed;
    }

    public IEnumerable<T> Vertices => _adjacency.Keys;
    public int VertexCount => _adjacency.Count;

    public bool ContainsVertex(T vertex) => _adjacency.ContainsKey(vertex);

    public bool AddVertex(T vertex)
    {
        if (_adjacency.ContainsKey(vertex)) return false;
        _adjacency[vertex] = new List<Edge<T>>();
        return true;
    }

    public void AddEdge(T from, T to, double weight = 1)
    {
        AddVertex(from);
        AddVertex(to);

        if (HasEdge(from, to)) return;

        _adjacency[from].Add(new Edge<T>(from, to, weight));
        if (!IsDirected && !from.Equals(to))
        {
            _adjacency[to].Add(new Edge<T>(to, from, weight));
        }
        EdgeCount++;
    }

    public bool HasEdge(T from, T to)
    {
        return _adjacency.TryGetValue(from, out var edges) && edges.Any(e => e.To.Equals(to));
    }

    public IReadOnlyList<Edge<T>> EdgesFrom(T vertex)
    {
        if (!_adjacency.TryGetValue(vertex, out var edges))
        {
            throw new KeyNotFoundException($"El vértice '{vertex}' no existe en el grafo.");
        }
        return edges;
    }

    public IEnumerable<T> Neighbors(T vertex) => EdgesFrom(vertex).Select(e => e.To);

    public int Degree(T vertex) => EdgesFrom(vertex).Count;

    public int InDegree(T vertex)
    {
        return _adjacency.Values.Sum(edges => edges.Count(e => e.To.Equals(vertex)));
    }

    public bool RemoveEdge(T from, T to)
    {
        if (!HasEdge(from, to)) return false;

        _adjacency[from].RemoveAll(e => e.To.Equals(to));
        if (!IsDirected) _adjacency[to].RemoveAll(e => e.To.Equals(from));
        EdgeCount--;
        return true;
    }

    public bool RemoveVertex(T vertex)
    {
        if (!_adjacency.Remove(vertex, out var outgoing)) return false;

        EdgeCount -= outgoing.Count;
        foreach (var edges in _adjacency.Values)
        {
            int removed = edges.RemoveAll(e => e.To.Equals(vertex));
            if (IsDirected) EdgeCount -= removed;
        }
        return true;
    }

    public IEnumerable<Edge<T>> Edges()
    {
        var reported = new HashSet<(T, T)>();

        foreach (var edges in _adjacency.Values)
        {
            foreach (var edge in edges)
            {
                if (!IsDirected && reported.Contains((edge.To, edge.From))) continue;
                reported.Add((edge.From, edge.To));
                yield return edge;
            }
        }
    }

    public void Print()
    {
        Console.WriteLine($"{(IsDirected ? "Directed" : "Undirected")} graph: {VertexCount} vertices, {EdgeCount} edges");
        foreach (var (vertex, edges) in _adjacency)
        {
            string list = edges.Count == 0
                ? "(none)"
                : string.Join(", ", edges.Select(e => e.Weight == 1 ? $"{e.To}" : $"{e.To}({e.Weight})"));
            Console.WriteLine($"  {vertex} -> {list}");
        }
    }
}