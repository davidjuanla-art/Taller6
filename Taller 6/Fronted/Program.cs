using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Backend;
using StreetGraphFile.backend;

namespace StreetGraphFile
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            string cityPath = @"C:\Users\Acer 23\Downloads\city.txt";
            string packagesPath = @"C:\Users\Acer 23\Downloads\packages.txt";

            try
            {
                if (!File.Exists(cityPath) || !File.Exists(packagesPath))
                {
                    Console.WriteLine("Verifica que existan city.txt y packages.txt en la ruta indicada.");
                    return;
                }

                Graph<string> graph = GraphFile.Load(cityPath);
                List<PackageTask> tasks = PackageFile.Load(packagesPath, graph);

                Console.WriteLine($"Grafo: {graph.VertexCount} nodos, {graph.EdgeCount} aristas dirigidas.");
                Console.WriteLine($"Tareas cargadas: {tasks.Count}");
                Console.WriteLine();

                if (tasks.Count > 0)
                {
                    // Ejemplo: ir desde "A" hasta la ubicación de la primera tarea
                    string origin = "A";
                    string destination = tasks[0].Location;

                    if (graph.ContainsVertex(origin) && graph.ContainsVertex(destination))
                    {
                        ShortestPathResult<string> result = ShortestPaths.Dijkstra(graph, origin);
                        List<string> path = result.GetPath(destination);
                        double? distance = result.GetDistance(destination);

                        Console.WriteLine($"Ruta más corta de '{origin}' a '{destination}' ({tasks[0]}):");
                        if (path.Count == 0 || distance == null)
                        {
                            Console.WriteLine("  No existe camino disponible.");
                        }
                        else
                        {
                            Console.WriteLine($"  Camino: {string.Join(" -> ", path)}");
                            Console.WriteLine($"  Distancia total: {distance} m");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error:");
                Console.WriteLine(ex.Message);
            }
        }
    }
}