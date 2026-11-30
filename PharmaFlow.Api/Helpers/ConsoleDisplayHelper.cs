namespace PharmaFlow.Api.Helpers;

public static class ConsoleDisplayHelper
{
    public static void Header(string title)
    {
        System.Console.WriteLine();
        System.Console.WriteLine("==================================================");
        System.Console.WriteLine($"  {title}");
        System.Console.WriteLine("==================================================");
        System.Console.WriteLine();
    }

    public static void Success(string message)
    {
        WriteColored(message, ConsoleColor.Green);
        Pause();
    }

    public static void Error(string message)
    {
        WriteColored(message, ConsoleColor.Red);
        Pause();
    }

    public static void Warning(string message)
    {
        WriteColored(message, ConsoleColor.Yellow);
        Pause();
    }

    public static void Message(string message) => Success(message);

    public static void WriteColored(string message, ConsoleColor color)
    {
        var old = System.Console.ForegroundColor;
        System.Console.ForegroundColor = color;
        System.Console.WriteLine();
        System.Console.WriteLine(message);
        System.Console.ForegroundColor = old;
    }

    public static void Table(string[] headers, IEnumerable<string[]> rows)
    {
        var data = rows.ToList();

        if (data.Count == 0)
        {
            System.Console.WriteLine("No records found.");
            System.Console.WriteLine();
            return;
        }

        const int pageSize = 5;
        var totalPages = (int)Math.Ceiling(data.Count / (double)pageSize);
        var currentPage = 0;

        var widths = headers
            .Select((h, i) => Math.Max(
                h.Length,
                data.Max(r => i < r.Length ? (r[i] ?? "").Length : 0)))
            .ToArray();

        const int max = 30;

        for (var i = 0; i < widths.Length; i++)
            widths[i] = Math.Min(widths[i], max);

        string Cell(string value, int width)
        {
            value ??= "";

            if (value.Length > width)
                value = value[..Math.Max(1, width - 3)] + "...";

            return value.PadRight(width);
        }

        while (true)
        {
            System.Console.Clear();

            var pageRows = data
                .Skip(currentPage * pageSize)
                .Take(pageSize)
                .ToList();

            System.Console.WriteLine(
                string.Join(" | ",
                headers.Select((h, i) => Cell(h, widths[i]))));

            System.Console.WriteLine(
                string.Join("-+-",
                widths.Select(w => new string('-', w))));

            foreach (var row in pageRows)
            {
                System.Console.WriteLine(
                    string.Join(" | ",
                    headers.Select((_, i) =>
                        Cell(
                            i < row.Length ? row[i] : "",
                            widths[i]))));
            }

            System.Console.WriteLine();
            System.Console.WriteLine($"Page {currentPage + 1} of {totalPages}");
            System.Console.WriteLine("N - Next Page | P - Previous Page | Q - Exit");

            var choice = System.Console.ReadLine()?.Trim().ToUpperInvariant();

            if (choice == "N")
            {
                if (currentPage < totalPages - 1)
                {
                    currentPage++;
                }
                else
                {
                    System.Console.WriteLine("Already on last page.");
                }
            }
            else if (choice == "P")
            {
                if (currentPage > 0)
                {
                    currentPage--;
                }
                else
                {
                    System.Console.WriteLine("Already on first page.");
                }
            }
            else if (choice == "Q")
            {
                System.Console.WriteLine();
                return;
            }
        }
    }

    public static void Pause()
    {
        System.Console.WriteLine();
        System.Console.WriteLine("Press Enter to continue...");
        System.Console.ReadLine();
    }
}