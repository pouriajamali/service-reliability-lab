namespace ServiceReliability;

public sealed record DeadlineDependency(string Name, IReadDependency Dependency);

public sealed record DeadlineAttempt(string Dependency, string Outcome, TimeSpan StartedAt,
    TimeSpan Elapsed, TimeSpan RemainingBefore, TimeSpan RemainingAfter, TimeSpan Limit,
    bool CancellationRequested);

public sealed record DeadlineResult(string Outcome, string? Value, TimeSpan Budget, TimeSpan Elapsed,
    IReadOnlyList<DeadlineAttempt> Attempts);

/// <summary>Try alternatives in order under one monotonic, exclusive request deadline.</summary>
public sealed class RequestDeadline(TimeProvider clock)
{
    public async Task<DeadlineResult> ReadAsync(IReadOnlyList<DeadlineDependency> alternatives,
        TimeSpan budget, TimeSpan attemptLimit, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(budget, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(attemptLimit, TimeSpan.Zero);
        // CancellationTokenSource uses the underlying timer's supported delay range.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(attemptLimit, TimeSpan.FromMilliseconds(uint.MaxValue - 1));
        var requestStart = clock.GetTimestamp();
        var attempts = new List<DeadlineAttempt>();

        TimeSpan Elapsed() => clock.GetElapsedTime(requestStart);
        foreach (var alternative in alternatives)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var start = Elapsed();
            var remaining = budget - start;
            if (remaining <= TimeSpan.Zero)
            {
                attempts.Add(new(alternative.Name, "rejected-deadline", start, TimeSpan.Zero,
                    TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, false));
                break;
            }

            var limit = remaining < attemptLimit ? remaining : attemptLimit;
            using var timer = new CancellationTokenSource(limit, clock);
            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, cancellationToken);
            string? value = null;
            var outcome = "succeeded";
            try
            {
                attempt.Token.ThrowIfCancellationRequested();
                var read = alternative.Dependency.ReadAsync(attempt.Token);
                value = await read.WaitAsync(attempt.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (timer.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                outcome = "cancelled-deadline";
            }

            cancellationToken.ThrowIfCancellationRequested();
            var end = Elapsed();
            if (timer.IsCancellationRequested || end - start >= limit)
            {
                // A result at the boundary loses, even if the timer callback has not run yet.
                attempt.Cancel();
                outcome = "cancelled-deadline";
            }
            var after = end < budget ? budget - end : TimeSpan.Zero;
            attempts.Add(new(alternative.Name, outcome, start, end - start, remaining, after,
                limit, attempt.IsCancellationRequested));
            if (outcome == "succeeded")
                return new(outcome, value, budget, end, attempts.AsReadOnly());
        }

        cancellationToken.ThrowIfCancellationRequested();
        var elapsed = Elapsed();
        return new(elapsed >= budget ? "deadline-exhausted" : "alternatives-exhausted",
            null, budget, elapsed, attempts.AsReadOnly());
    }
}