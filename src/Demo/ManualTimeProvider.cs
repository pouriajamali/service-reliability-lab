// A single-threaded clock for the demo and verifier. Only one attempt runs at a time.
internal sealed class ManualTimeProvider : TimeProvider
{
    private long ticks;
    private DeadlineTimer? timer;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => ticks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (timer is not null || period != Timeout.InfiniteTimeSpan)
            throw new InvalidOperationException("The scenario clock supports one one-shot timer.");
        timer = new DeadlineTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    public void Advance(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var target = checked(ticks + duration.Ticks);
        if (timer is { } pending && pending.Due <= target)
        {
            ticks = pending.Due;
            pending.Fire();
        }
        cancellationToken.ThrowIfCancellationRequested();
        ticks = target;
    }

    private sealed class DeadlineTimer(ManualTimeProvider clock, TimerCallback callback, object? state) : ITimer
    {
        public long Due { get; private set; }
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan)
                throw new InvalidOperationException("Periodic timers are outside the scenario.");
            Due = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : checked(clock.ticks + dueTime.Ticks);
            return true;
        }

        public void Fire()
        {
            Due = long.MaxValue;
            callback(state);
        }

        public void Dispose()
        {
            if (ReferenceEquals(clock.timer, this))
                clock.timer = null;
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}