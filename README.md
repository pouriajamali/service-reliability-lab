# Service Reliability Lab

Maintained by [Pouria Jamali](https://github.com/pouriajamali).

A dependency can spend most of a request's time budget before a fallback even starts. This C#/.NET lab shows how to cap each attempt, pass the remaining budget to the next dependency, and stop admitting attempts at the shared deadline. The sample also includes bounded read retries, circuit recovery and an offline browser replay.

[Current source preview v0.1.5-preview.1](https://github.com/pouriajamali/service-reliability-lab/releases/tag/v0.1.5-preview.1) · [Deadline report](demo/deadline-results.json) · [Upgrade and report contract](docs/REQUEST-DEADLINE.md)

```mermaid
flowchart LR
    A["Start with 100 ms"] --> B["Primary cancelled after 60 ms"]
    B --> C["Fallback gets the 40 ms remainder"]
    C --> D["Success at 85 ms"]
    C --> E["Cancel at 100 ms"]
    E --> F["Reject extra attempt"]
```

## Run the deadline demo

Install the exact [.NET SDK 10.0.404](https://dotnet.microsoft.com/download/dotnet/10.0) selected by [global.json](global.json). Git is optional if you download the source ZIP. The projects use only the .NET base class library.

```sh
dotnet run --project src/Demo -c Release -- --deadline artifacts/deadline-results.json
dotnet run --project tests/Verify -c Release
```

The demo exits 0 after writing both scenarios. An exhausted request appears as an outcome in the JSON. Calling `--deadline` without exactly one output path exits 2. The verifier exits 0 with `PASS 85 independent checks`; a failed check exits nonzero.

| Scenario | Primary | Fallback | Extra | Request |
| --- | --- | --- | --- | --- |
| Fallback succeeds | 70 ms configured, cancelled at 60 ms | 25 ms configured, succeeds with 15 ms left | Unneeded | Success at 85 ms |
| Shared deadline exhausted | 70 ms configured, cancelled at 60 ms | 80 ms configured, cancelled after its 40 ms allowance | Rejected before invocation | Deadline exhausted at 100 ms |

The report gives each attempted dependency's start, elapsed time, time remaining, and cancellation status. See [RequestDeadline.cs](src/Reliability/RequestDeadline.cs) for sequential admission and [DeadlineChecks.cs](tests/Verify/DeadlineChecks.cs) for the boundary regressions.

## Circuit policy and browser replay

The [hosted replay](https://pouriajamali.site/demo/service-reliability/) and [v0.1.4-preview.1 offline HTML](https://github.com/pouriajamali/service-reliability-lab/releases/download/v0.1.4-preview.1/service-reliability-demo.html) show the original four circuit scenarios. Select **Outage → circuit opens** to see six dependency calls, one blocked request and an Open circuit. The recovery scenario admits one probe. Run the source demo above for the new deadline comparison.

```sh
dotnet run --project src/Demo -c Release -- artifacts/traces.json
python scripts/compare_traces.py
python scripts/build_demo.py --check
```

[ReadPolicy.cs](src/Reliability/ReadPolicy.cs) implements bounded per-read attempts, a 200 ms waiting timeout, a circuit that opens after two exhausted reads and a single recovery probe. [DESIGN.md](docs/DESIGN.md) covers classification, circuit epochs, telemetry and the optional GET adapter.

## Source release and upgrade

See the [changelog](CHANGELOG.md) and [upgrade guide](docs/REQUEST-DEADLINE.md). The current release provides a source ZIP and `SHA256SUMS.txt`. Extract the ZIP to run the same offline examples. For the current ZIP, compare `sha256sum --check SHA256SUMS.txt` on Linux or `Get-FileHash -Algorithm SHA256 ./service-reliability-lab-v0.1.5-preview.1.zip` on PowerShell with the published checksum. The signed commit and annotated tag identify the source tree.

To reproduce and inspect the ZIP, use Git and Python 3.12+ from a clean checkout of the tag:

```sh
python scripts/package.py --commit "$(git rev-parse HEAD)"
python scripts/check_package.py --directory artifacts/release-v0.1.5-preview.1 --commit "$(git rev-parse HEAD)" --repository .
```

The package contains the pinned SDK selection, source, documentation and synthetic examples. Earlier assets and their detached checksum verification instructions remain in [v0.1.4-preview.1](https://github.com/pouriajamali/service-reliability-lab/blob/v0.1.4-preview.1/README.md#verify-a-download).

## Scope and feedback

Both demos use synthetic inputs. The deadline comparison uses a controllable clock and cooperative cancellation for its synthetic work. With a real adapter, caller waiting is bounded by asynchronous cancellation and timer scheduling. Work that ignores cancellation can continue, and an adapter must return its `Task` promptly. These examples provide policy evidence for a developer preview. Production reliability and real-world service latency require their own validation.

[Report a bug or ask a question](https://github.com/pouriajamali/service-reliability-lab/issues) · [Contributing](CONTRIBUTING.md) · [Private security reports](SECURITY.md) · [License](LICENSE)