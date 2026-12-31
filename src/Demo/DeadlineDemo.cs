using System.Text.Json;
using ServiceReliability;

internal static class DeadlineDemo
{
    public static async Task WriteAsync(string path)
    {
        var scenarios = new[]
        {
            await RunAsync("fallback-succeeds", ("primary", 70), ("fallback", 25)),
            await RunAsync("shared-deadline-exhausted", ("primary", 70), ("fallback", 80), ("extra", 1))
        };
        var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            schema = "service-reliability-deadline-v1",
            scenarios
        }, options).Replace("\r\n", "\n") + "\n");
        Console.WriteLine($"Generated two shared-deadline scenarios: {path}");
    }

    private static async Task<object> RunAsync(string id, params (string Name, int DelayMs)[] schedule)
    {
        var clock = new ManualTimeProvider();
        var alternatives = schedule
            .Select(step => new DeadlineDependency(step.Name, new SyntheticRead(clock, step.DelayMs, step.Name)))
            .ToArray();
        var result = await new RequestDeadline(clock).ReadAsync(alternatives, Ms(100), Ms(60));
        return new
        {
            id,
            requestBudgetMs = result.Budget.TotalMilliseconds,
            attemptCapMs = 60,
            elapsedMs = result.Elapsed.TotalMilliseconds,
            result.Outcome,
            result.Value,
            attempts = result.Attempts.Select(attempt => new
            {
                attempt.Dependency,
                scheduledDelayMs = schedule.Single(step => step.Name == attempt.Dependency).DelayMs,
                attempt.Outcome,
                startedAtMs = attempt.StartedAt.TotalMilliseconds,
                elapsedMs = attempt.Elapsed.TotalMilliseconds,
                remainingBeforeMs = attempt.RemainingBefore.TotalMilliseconds,
                remainingAfterMs = attempt.RemainingAfter.TotalMilliseconds,
                limitMs = attempt.Limit.TotalMilliseconds,
                attempt.CancellationRequested
            })
        };
    }

    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    private sealed class SyntheticRead(ManualTimeProvider clock, int delayMs, string value) : IReadDependency
    {
        public Task<string> ReadAsync(CancellationToken token)
        {
            clock.Advance(Ms(delayMs), token);
            return Task.FromResult(value);
        }
    }
}