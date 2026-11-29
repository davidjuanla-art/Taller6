// C:\Users\Acer 23\OneDrive\Desktop\city_mini.txt
//C:\Users\Acer 23\OneDrive\Desktop\packages_mini.txt

namespace StreetGraphFile.backend;

public static class RoutePlanner
{
    private const int DefaultSeed = 20261129;
    private const int MultiStartTrials = 10;

    public static void ValidateReachability(
        Graph<string> graph,
        IReadOnlyList<Package> packages,
        string startLocation)
    {
        if (graph == null) throw new ArgumentNullException(nameof(graph));
        if (packages == null) throw new ArgumentNullException(nameof(packages));

        if (string.IsNullOrWhiteSpace(startLocation) || !graph.ContainsVertex(startLocation))
            throw new InvalidOperationException($"La posición inicial '{startLocation}' no existe en el mapa.");

        var dijkstraCache = new Dictionary<string, ShortestPathResult<string>>();
        ShortestPathResult<string> GetDijkstra(string node)
        {
            if (!dijkstraCache.TryGetValue(node, out var res))
            {
                res = ShortestPaths.Dijkstra(graph, node);
                dijkstraCache[node] = res;
            }
            return res;
        }

        var fromStart = GetDijkstra(startLocation);

        foreach (var pkg in packages)
        {
            if (!fromStart.GetDistance(pkg.Pickup).HasValue)
                throw new InvalidOperationException(
                    $"El punto de recogida '{pkg.Pickup}' del paquete {pkg.Id} no es alcanzable desde la posición inicial '{startLocation}'.");

            if (!fromStart.GetDistance(pkg.Delivery).HasValue)
                throw new InvalidOperationException(
                    $"El punto de entrega '{pkg.Delivery}' del paquete {pkg.Id} no es alcanzable desde la posición inicial '{startLocation}'.");

            if (!GetDijkstra(pkg.Pickup).GetDistance(pkg.Delivery).HasValue)
                throw new InvalidOperationException(
                    $"La entrega del paquete {pkg.Id} en '{pkg.Delivery}' no es alcanzable desde su recogida en '{pkg.Pickup}'.");
        }

        var taskLocations = new HashSet<string>();
        foreach (var pkg in packages)
        {
            taskLocations.Add(pkg.Pickup);
            taskLocations.Add(pkg.Delivery);
        }

        foreach (string loc in taskLocations)
        {
            var fromLoc = GetDijkstra(loc);
            int reachableOthers = taskLocations.Count(other => other != loc && fromLoc.GetDistance(other).HasValue);

            if (taskLocations.Count > 1 && reachableOthers == 0)
            {
                throw new InvalidOperationException(
                    $"Desde la ubicación '{loc}' no es posible continuar hacia otras ubicaciones de recogida o entrega.");
            }
        }
    }

    public static PlannedRoute Plan(
        Graph<string> graph,
        IReadOnlyList<Package> packages,
        string startLocation,
        int seed = DefaultSeed)
    {
        ValidateReachability(graph, packages, startLocation);

        var allLocations = new List<string> { startLocation };
        var locToIndex = new Dictionary<string, int> { [startLocation] = 0 };

        foreach (var pkg in packages)
        {
            if (!locToIndex.ContainsKey(pkg.Pickup))
            {
                locToIndex[pkg.Pickup] = allLocations.Count;
                allLocations.Add(pkg.Pickup);
            }
            if (!locToIndex.ContainsKey(pkg.Delivery))
            {
                locToIndex[pkg.Delivery] = allLocations.Count;
                allLocations.Add(pkg.Delivery);
            }
        }

        int nLocs = allLocations.Count;
        var dijkstraResults = new ShortestPathResult<string>[nLocs];
        double[,] distMatrix = new double[nLocs, nLocs];

        for (int i = 0; i < nLocs; i++)
        {
            dijkstraResults[i] = ShortestPaths.Dijkstra(graph, allLocations[i]);
            for (int j = 0; j < nLocs; j++)
            {
                distMatrix[i, j] = dijkstraResults[i].GetDistance(allLocations[j]) ?? double.PositiveInfinity;
            }
        }

        int nPkgs = packages.Count;
        int[] pickupLocIdx = new int[nPkgs];
        int[] deliveryLocIdx = new int[nPkgs];
        for (int p = 0; p < nPkgs; p++)
        {
            pickupLocIdx[p] = locToIndex[packages[p].Pickup];
            deliveryLocIdx[p] = locToIndex[packages[p].Delivery];
        }

        int ActionLoc(int act) => act < nPkgs ? pickupLocIdx[act] : deliveryLocIdx[act - nPkgs];

        double EvalSeq(int[] seq)
        {
            double total = 0;
            int curLoc = 0;
            for (int i = 0; i < seq.Length; i++)
            {
                int nextLoc = ActionLoc(seq[i]);
                if (nextLoc != curLoc)
                {
                    double d = distMatrix[curLoc, nextLoc];
                    if (double.IsPositiveInfinity(d)) return double.PositiveInfinity;
                    total += d;
                    curLoc = nextLoc;
                }
            }
            return total;
        }

        int[] bestSeq = BuildNearestNeighbor(nPkgs, distMatrix, pickupLocIdx, deliveryLocIdx);
        bestSeq = Improve(bestSeq, nPkgs, EvalSeq);
        double bestCost = EvalSeq(bestSeq);

        Random rng = new(seed);
        for (int trial = 0; trial < MultiStartTrials; trial++)
        {
            int[] candidate = BuildRandomizedInsertion(nPkgs, rng, EvalSeq);
            candidate = Improve(candidate, nPkgs, EvalSeq);
            double cost = EvalSeq(candidate);
            if (cost < bestCost)
            {
                bestSeq = candidate;
                bestCost = cost;
            }
        }

        var actionItems = new List<PackageActionItem>(bestSeq.Length);
        foreach (int act in bestSeq)
        {
            if (act < nPkgs)
                actionItems.Add(new PackageActionItem(StopType.Pickup, packages[act].Id));
            else
                actionItems.Add(new PackageActionItem(StopType.Delivery, packages[act - nPkgs].Id));
        }

        var pkgDict = packages.ToDictionary(p => p.Id);
        List<Stop> groupedStops = GroupAndOrderStops(actionItems, pkgDict);

        List<string> origins = new(groupedStops.Count);
        List<double> segDistances = new(groupedStops.Count);
        List<List<string>> segPaths = new(groupedStops.Count);
        double totalDistance = 0;

        string current = startLocation;
        foreach (Stop stop in groupedStops)
        {
            var dijkstra = dijkstraResults[locToIndex[current]];
            double? dist = dijkstra.GetDistance(stop.Location);
            List<string> path = dijkstra.GetPath(stop.Location);

            if (!dist.HasValue || path.Count == 0)
                throw new InvalidOperationException($"No existe un camino válido desde '{current}' hasta '{stop.Location}'.");

            origins.Add(current);
            segDistances.Add(dist.Value);
            segPaths.Add(path);
            totalDistance += dist.Value;
            current = stop.Location;
        }

        var route = new PlannedRoute(startLocation, groupedStops, origins, segDistances, segPaths, totalDistance);

        if (!IsValid(route, packages, graph, out string error))
            throw new InvalidOperationException($"La ruta generada no es válida: {error}");

        return route;
    }

    private static int[] BuildNearestNeighbor(
        int nPkgs,
        double[,] distMatrix,
        int[] pickupLocIdx,
        int[] deliveryLocIdx)
    {
        bool[] picked = new bool[nPkgs];
        bool[] delivered = new bool[nPkgs];
        int[] seq = new int[nPkgs * 2];
        int curLoc = 0;

        for (int step = 0; step < seq.Length; step++)
        {
            int bestAct = -1;
            int bestLoc = -1;
            double bestDist = double.PositiveInfinity;

            for (int p = 0; p < nPkgs; p++)
            {
                if (!picked[p])
                {
                    int loc = pickupLocIdx[p];
                    double d = distMatrix[curLoc, loc];
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestLoc = loc;
                        bestAct = p;
                    }
                }
                else if (!delivered[p])
                {
                    int loc = deliveryLocIdx[p];
                    double d = distMatrix[curLoc, loc];
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestLoc = loc;
                        bestAct = nPkgs + p;
                    }
                }
            }

            seq[step] = bestAct;
            curLoc = bestLoc;
            if (bestAct < nPkgs) picked[bestAct] = true;
            else delivered[bestAct - nPkgs] = true;
        }

        return seq;
    }

    private static int[] BuildRandomizedInsertion(int nPkgs, Random rng, Func<int[], double> evalSeq)
    {
        int[] order = Enumerable.Range(0, nPkgs).OrderBy(_ => rng.Next()).ToArray();
        var seq = new List<int>(nPkgs * 2);

        foreach (int p in order)
        {
            int pickAct = p;
            int delAct = nPkgs + p;
            int len = seq.Count;
            int[] bestArr = Array.Empty<int>();
            double bestCost = double.PositiveInfinity;

            for (int pIdx = 0; pIdx <= len; pIdx++)
            {
                for (int dIdx = pIdx + 1; dIdx <= len + 1; dIdx++)
                {
                    int[] cand = new int[len + 2];
                    int src = 0;
                    for (int k = 0; k < cand.Length; k++)
                    {
                        if (k == pIdx) cand[k] = pickAct;
                        else if (k == dIdx) cand[k] = delAct;
                        else cand[k] = seq[src++];
                    }

                    double cost = evalSeq(cand);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestArr = cand;
                    }
                }
            }

            seq = bestArr.ToList();
        }

        return seq.ToArray();
    }

    private static int[] Improve(int[] initialSeq, int nPkgs, Func<int[], double> evalSeq)
    {
        int[] best = (int[])initialSeq.Clone();
        double bestCost = evalSeq(best);
        bool improved = true;

        while (improved)
        {
            improved = false;

            for (int p = 0; p < nPkgs; p++)
            {
                int pickAct = p;
                int delAct = nPkgs + p;
                int[] reduced = new int[best.Length - 2];
                int r = 0;
                for (int i = 0; i < best.Length; i++)
                {
                    if (best[i] != pickAct && best[i] != delAct)
                        reduced[r++] = best[i];
                }

                for (int pIdx = 0; pIdx <= reduced.Length; pIdx++)
                {
                    for (int dIdx = pIdx + 1; dIdx <= reduced.Length + 1; dIdx++)
                    {
                        int[] cand = new int[best.Length];
                        int src = 0;
                        for (int k = 0; k < cand.Length; k++)
                        {
                            if (k == pIdx) cand[k] = pickAct;
                            else if (k == dIdx) cand[k] = delAct;
                            else cand[k] = reduced[src++];
                        }

                        if (!HasValidPrecedence(cand, nPkgs))
                            continue;

                        double cost = evalSeq(cand);
                        if (cost + 1e-6 < bestCost)
                        {
                            best = cand;
                            bestCost = cost;
                            improved = true;
                        }
                    }
                }
            }

            for (int from = 0; from < best.Length; from++)
            {
                int moving = best[from];
                int pkg = moving < nPkgs ? moving : moving - nPkgs;
                bool isPickup = moving < nPkgs;

                int partnerPos = -1;
                int partnerAct = isPickup ? nPkgs + pkg : pkg;
                for (int i = 0; i < best.Length; i++)
                {
                    if (best[i] == partnerAct)
                    {
                        partnerPos = i;
                        break;
                    }
                }

                int minTo = isPickup ? 0 : partnerPos + 1;
                int maxTo = isPickup
                    ? (from < partnerPos ? partnerPos - 1 : partnerPos)
                    : best.Length - 1;

                for (int to = minTo; to <= maxTo; to++)
                {
                    if (to == from) continue;

                    int[] cand = (int[])best.Clone();
                    if (from < to)
                    {
                        Array.Copy(cand, from + 1, cand, from, to - from);
                        cand[to] = moving;
                    }
                    else
                    {
                        Array.Copy(cand, to, cand, to + 1, from - to);
                        cand[to] = moving;
                    }

                    if (!HasValidPrecedence(cand, nPkgs))
                        continue;

                    double cost = evalSeq(cand);
                    if (cost + 1e-6 < bestCost)
                    {
                        best = cand;
                        bestCost = cost;
                        improved = true;
                    }
                }
            }
        }

        return best;
    }

    private static bool HasValidPrecedence(int[] seq, int nPkgs)
    {
        bool[] picked = new bool[nPkgs];
        for (int i = 0; i < seq.Length; i++)
        {
            int act = seq[i];
            if (act < nPkgs)
            {
                picked[act] = true;
            }
            else
            {
                int pkg = act - nPkgs;
                if (!picked[pkg])
                    return false;
            }
        }
        return true;
    }

    public static bool IsValid(
        PlannedRoute route,
        IReadOnlyList<Package> packages,
        Graph<string> graph,
        out string reason)
    {
        reason = string.Empty;

        if (route.Stops.Count != route.Origins.Count ||
            route.Stops.Count != route.SegmentDistances.Count ||
            route.Stops.Count != route.SegmentPaths.Count)
        {
            reason = "Inconsistencia en la cantidad de paradas, orígenes, tramos o caminos.";
            return false;
        }

        var expectedIds = packages.Select(p => p.Id).ToHashSet();
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        double computedSum = 0;
        string expectedOrigin = route.StartLocation;

        for (int i = 0; i < route.Stops.Count; i++)
        {
            string origin = route.Origins[i];
            Stop stop = route.Stops[i];
            double segDist = route.SegmentDistances[i];
            List<string> path = route.SegmentPaths[i];

            if (origin != expectedOrigin)
            {
                reason = $"El origen de la parada {i + 1} ('{origin}') no coincide con '{expectedOrigin}'.";
                return false;
            }

            if (path.Count == 0 || path[0] != origin || path[^1] != stop.Location)
            {
                reason = $"El camino de la parada {i + 1} no conecta '{origin}' con '{stop.Location}'.";
                return false;
            }

            double pathWeight = 0;
            for (int p = 0; p < path.Count - 1; p++)
            {
                string u = path[p];
                string v = path[p + 1];
                Edge<string>? matched = null;
                foreach (var e in graph.EdgesFrom(u))
                {
                    if (e.To == v)
                    {
                        matched = e;
                        break;
                    }
                }
                if (matched == null)
                {
                    reason = $"Tramo inválido o en contravía de '{u}' a '{v}' en la parada {i + 1}.";
                    return false;
                }
                pathWeight += matched.Value.Weight;
            }

            if (Math.Abs(pathWeight - segDist) > 1e-6)
            {
                reason = $"La distancia del tramo {i + 1} ({segDist}) no coincide con la suma de sus calles ({pathWeight}).";
                return false;
            }

            computedSum += segDist;
            expectedOrigin = stop.Location;

            foreach (var action in stop.Actions)
            {
                if (!expectedIds.Contains(action.PackageId))
                {
                    reason = $"Paquete desconocido {action.PackageId} en la parada {i + 1}.";
                    return false;
                }

                if (action.Type == StopType.Pickup)
                {
                    if (!pickedUp.Add(action.PackageId))
                    {
                        reason = $"El paquete {action.PackageId} se recogió más de una vez.";
                        return false;
                    }
                }
                else
                {
                    if (!pickedUp.Contains(action.PackageId))
                    {
                        reason = $"El paquete {action.PackageId} se intentó entregar antes de recogerse.";
                        return false;
                    }
                    if (!delivered.Add(action.PackageId))
                    {
                        reason = $"El paquete {action.PackageId} se entregó más de una vez.";
                        return false;
                    }
                }
            }
        }

        if (pickedUp.Count != expectedIds.Count || delivered.Count != expectedIds.Count)
        {
            reason = "No todos los paquetes fueron recogidos y entregados exactamente una vez.";
            return false;
        }

        if (Math.Abs(computedSum - route.TotalDistance) > 1e-6)
        {
            reason = $"El total ({route.TotalDistance}) no coincide con la suma de los tramos ({computedSum}).";
            return false;
        }

        return true;
    }

    private static List<Stop> GroupAndOrderStops(
        List<PackageActionItem> sequence,
        Dictionary<int, Package> pkgDict)
    {
        List<Stop> result = new();

        foreach (var item in sequence)
        {
            string loc = item.Type == StopType.Pickup
                ? pkgDict[item.PackageId].Pickup
                : pkgDict[item.PackageId].Delivery;

            if (result.Count > 0 && result[^1].Location == loc)
            {
                result[^1].Actions.Add(item);
            }
            else
            {
                result.Add(new Stop(loc, new[] { item }));
            }
        }

        foreach (var stop in result)
        {
            if (stop.Actions.Count > 1)
            {
                var deliveries = stop.Actions.Where(a => a.Type == StopType.Delivery).ToList();
                var pickups = stop.Actions.Where(a => a.Type == StopType.Pickup).ToList();
                stop.Actions.Clear();
                stop.Actions.AddRange(deliveries);
                stop.Actions.AddRange(pickups);
            }
        }

        return result;
    }
}