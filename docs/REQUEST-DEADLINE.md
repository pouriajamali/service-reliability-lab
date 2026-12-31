# Shared request deadline

The local demo compares sequential alternatives under a shared 100 ms request deadline with a 60 ms per-attempt cap. The duration granted to each attempt is the smaller of the cap and the remaining request budget. A monotonic clock measures elapsed time. A result at an attempt's exact limit loses and an extra attempt is rejected at zero remaining budget.

```sh
dotnet run --project src/Demo -c Release -- --deadline artifacts/deadline-results.json
dotnet run --project tests/Verify -c Release
```

The first scenario cancels the primary at 60 ms and returns the fallback value at 85 ms. The second cancels the fallback at 100 ms and records the rejected extra attempt. The [checked-in report](../demo/deadline-results.json) captures both. The demo reflects virtual time and uses synthetic dependencies.

## Report contract

The top-level `schema` is `service-reliability-deadline-v1`. Each scenario records its request budget, attempt cap, elapsed time, outcome and optional value. Each decision records the dependency, configured synthetic delay, outcome, start and duration, remaining budget before and after, effective limit, and whether cancellation was requested. All times are numeric milliseconds from request start or durations.

- `succeeded` returns the first in-budget value.
- `cancelled-deadline` records that an admitted attempt exceeded its effective limit.
- `rejected-deadline` records the next unadmitted dependency when no time remains. Its duration and limit are zero.
- At the request level, `deadline-exhausted` records that the request budget was consumed and `alternatives-exhausted` records that the list ended before the shared deadline.

## Upgrade from v0.1.4-preview.1

Keep the exact .NET SDK 10.0.404. Existing callers of `ReadPolicy` and tools that consume `service-reliability-replay-v1` can keep their current entry points. The new `--deadline OUTPUT.json` command and `RequestDeadline` class are opt-in. The deadline report has its own schema. Use it for comparisons of sequential alternatives, and keep the circuit replay for the original four scenarios.

For an asynchronous adapter, `RequestDeadline` passes a linked token and bounds the asynchronous wait. Caller cancellation propagates and prevents further attempts. Only timed-out attempts advance to the next dependency. Other dependency exceptions propagate. Adapters must return the task promptly and cooperate with cancellation if the underlying work must stop. This sample uses no live dependencies or wall-clock latency measurements.