using ServiceReliability;

internal static class DeadlineChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var clock = new ManualTimeProvider();
        var primary = Stub(clock, 70, "primary");
        var fallback = Stub(clock, 25, "fallback");
        var extra = Stub(clock, 1, "extra");
        var result = await Read(clock, primary, fallback, extra);
        check(result.Outcome == "succeeded" && result.Value == "fallback", "deadline fallback returns successful value");
        check(result.Elapsed == Ms(85) && result.Budget == Ms(100), "successful request accounts for both attempts");
        check(result.Attempts is [var first, var second] && first.Outcome == "cancelled-deadline"
            && first.CancellationRequested && first.Elapsed == Ms(60) && first.RemainingAfter == Ms(40)
            && second.Outcome == "succeeded" && second.StartedAt == Ms(60)
            && second.RemainingBefore == Ms(40) && second.RemainingAfter == Ms(15),
            "attempt diagnostics distinguish cancellation and remaining budget");
        check(primary.Calls == 1 && fallback.Calls == 1 && extra.Calls == 0, "success ends alternative admission");

        clock = new();
        primary = Stub(clock, 70, "primary");
        fallback = Stub(clock, 80, "fallback");
        extra = Stub(clock, 1, "extra");
        result = await Read(clock, primary, fallback, extra);
        check(result.Outcome == "deadline-exhausted" && result.Value is null && result.Elapsed == Ms(100),
            "shared deadline ends at 100 ms");
        check(result.Attempts[1].Limit == Ms(40) && result.Attempts[1].Elapsed == Ms(40)
            && result.Attempts[1].CancellationRequested && result.Attempts[1].RemainingAfter == TimeSpan.Zero,
            "fallback receives only the request remainder");
        check(result.Attempts[2].Outcome == "rejected-deadline" && result.Attempts[2].Elapsed == TimeSpan.Zero
            && !result.Attempts[2].CancellationRequested && extra.Calls == 0, "extra attempt is rejected before invocation");
        check(result.Attempts.Sum(attempt => attempt.Elapsed.Ticks) == result.Budget.Ticks,
            "sum of attempt durations stays within exact request budget");

        clock = new();
        result = await Read(clock, Stub(clock, 60, "exact boundary"));
        check(result.Outcome == "alternatives-exhausted" && result.Attempts[0].CancellationRequested,
            "completion exactly at the attempt limit loses");
        clock = new();
        result = await Read(clock, Stub(clock, 59, "just inside"));
        check(result.Outcome == "succeeded" && result.Elapsed == Ms(59), "completion before the limit succeeds");

        clock = new();
        extra = Stub(clock, 0, "zero budget");
        result = await new RequestDeadline(clock).ReadAsync([new("zero budget", extra)], TimeSpan.Zero, Ms(60));
        check(result.Outcome == "deadline-exhausted" && result.Attempts[0].Outcome == "rejected-deadline"
            && extra.Calls == 0, "zero request budget never invokes a dependency");

        clock = new();
        var never = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken attemptedToken = default;
        var nonCooperative = new ReadStub("non-cooperative", token =>
        {
            attemptedToken = token;
            return never.Task;
        });
        var pending = Read(clock, nonCooperative);
        check(!pending.IsCompleted && nonCooperative.Calls == 1, "non-cooperative attempt initially waits");
        clock.Advance(Ms(60));
        result = await pending.WaitAsync(TimeSpan.FromSeconds(5));
        check(attemptedToken.IsCancellationRequested && !never.Task.IsCompleted
            && result.Attempts[0].Outcome == "cancelled-deadline", "budget cancels caller wait even when dependency ignores its token");
        never.SetResult("late");

        clock = new();
        using var caller = new CancellationTokenSource();
        never = new(TaskCreationOptions.RunContinuationsAsynchronously);
        nonCooperative = new("caller-cancelled", token =>
        {
            attemptedToken = token;
            return never.Task;
        });
        extra = Stub(clock, 1, "extra");
        pending = new RequestDeadline(clock).ReadAsync([new("caller-cancelled", nonCooperative), new("extra", extra)],
            Ms(100), Ms(60), caller.Token);
        caller.Cancel();
        try
        {
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            check(false, "caller cancellation must propagate");
        }
        catch (OperationCanceledException)
        {
            check(attemptedToken.IsCancellationRequested && extra.Calls == 0, "caller cancellation prevents fallback");
        }
        never.SetResult("late");
    }

    private static Task<DeadlineResult> Read(ManualTimeProvider clock, params ReadStub[] dependencies)
        => new RequestDeadline(clock).ReadAsync(dependencies.Select(d => new DeadlineDependency(d.Name, d)).ToArray(),
            Ms(100), Ms(60));

    private static ReadStub Stub(ManualTimeProvider clock, int delay, string name) => new(name, token =>
    {
        clock.Advance(Ms(delay), token);
        return Task.FromResult(name);
    });

    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    private sealed class ReadStub(string name, Func<CancellationToken, Task<string>> read) : IReadDependency
    {
        public string Name => name;
        public int Calls { get; private set; }
        public Task<string> ReadAsync(CancellationToken token)
        {
            Calls++;
            return read(token);
        }
    }
}