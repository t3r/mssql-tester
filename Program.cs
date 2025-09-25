using Microsoft.Data.SqlClient;
using System.Diagnostics.Tracing;
using System.Diagnostics;

class Program
{
    static async Task<int> Main(string[] args)
    {

        // Check if connection string was provided as command line argument
        if (args.Length == 0 || string.IsNullOrEmpty(args[0]))
        {
            Console.Error.WriteLine("Usage: dotnet run \"<connection_string>\"");
            Console.Error.WriteLine("Example: dotnet run \"Server=myserver;Database=mydb;User ID=myuser;Password=mypass;\"");
            return 1;
        }

        string connString = args[0];

        SqlClientEventListener? listener = null;
        if (args.Length > 1 && args[1] == "--verbose")
        {
            Console.WriteLine("Verbose logging enabled.");
            listener = new SqlClientEventListener();
        }

        var queries = new List<string>
        {
            "SELECT 1",
            "SELECT TOP 10 name, object_id FROM sys.objects",
            "SELECT COUNT(*) FROM sys.tables",
            "SELECT DB_NAME()",
            "SELECT GETUTCDATE()"
        };

        var random = new Random();
        var results = new Dictionary<string, List<long>>();
        var numProbes = 20;

        try
        {
            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            for (int i = 0; i < numProbes; i++)
            {
                // zufällige Query wählen
                string query = queries[random.Next(queries.Count)];
                if (!results.ContainsKey(query))
                    results[query] = new List<long>();

                var cmd = new SqlCommand(query, connection);

                var sw = Stopwatch.StartNew();
                await cmd.ExecuteScalarAsync();
                sw.Stop();

                results[query].Add(sw.ElapsedMilliseconds);

                // kleine Pause zwischen Queries
                await Task.Delay(500);
            }

            Console.WriteLine("Latenzmessung Ergebnisse:");
            Console.WriteLine(new string('-', 50));

            foreach (var kvp in results)
            {
                var latencies = kvp.Value;
                long min = latencies.Min();
                long max = latencies.Max();
                double avg = latencies.Average();

                Console.WriteLine($"Query: {kvp.Key}");
                Console.WriteLine($"  Min: {min} ms");
                Console.WriteLine($"  Max: {max} ms");
                Console.WriteLine($"  Avg: {avg:F2} ms");
                Console.WriteLine();
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Connection failed: {ex.Message}");
            return 1;
        }
        finally {
            listener?.Dispose();
        }
    }
}

class SqlClientEventListener : EventListener
{
    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "Microsoft.Data.SqlClient.EventSource")
        {
            EnableEvents(eventSource, EventLevel.Verbose, EventKeywords.All);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        var payload = eventData.Payload != null
            ? string.Join(", ", eventData.Payload)
            : string.Empty;

        Console.Error.WriteLine($"[SqlClient Event] {eventData.EventName}: {payload}");
    }
}

