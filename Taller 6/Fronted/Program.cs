using StreetGraphFile.backend;

try
{
    string cityPath = args.Length >= 1 && !string.IsNullOrWhiteSpace(args[0])
        ? args[0].Trim()
        : PromptNonEmpty("Enter the map file path ");

    string packagesPath = args.Length >= 2 && !string.IsNullOrWhiteSpace(args[1])
        ? args[1].Trim()
        : PromptNonEmpty("Enter the packages file path: ");

    string startLocation = args.Length >= 3 && !string.IsNullOrWhiteSpace(args[2])
        ? args[2].Trim()
        : PromptNonEmpty("Enter the delivery driver's starting location (e.g., D or A): ");

    Graph<string> cityGraph = CityFile.Load(cityPath);
    List<Package> packages = PackageFile.Load(packagesPath, cityGraph);

    PlannedRoute route = RoutePlanner.Plan(cityGraph, packages, startLocation);
    RoutePrinter.Print(cityGraph, packages, route, showSegmentPaths: true);

    return 0;
}
catch (Exception ex) when (ex is FileNotFoundException or FormatException or KeyNotFoundException or ArgumentException or InvalidOperationException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Unexpected error: {ex.Message}");
    return 1;
}

static string PromptNonEmpty(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(input))
            return input.Trim();

        Console.WriteLine("The value cannot be empty. Please try again..");
    }
}

