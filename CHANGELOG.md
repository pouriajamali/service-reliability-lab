# Changelog

## 0.1.5-preview.1

- Add a local C# demo of sequential fallback dependencies sharing a monotonic request deadline.
- Report cancelled attempts, remaining budget, successful fallback and deadline rejection in `service-reliability-deadline-v1` JSON.
- Keep the 71 circuit-policy checks and add 14 deadline assertions. Retain SDK 10.0.404, replay-v1 and the existing browser examples.
- Package exact Git source plus checksums. See the [upgrade and report contract](docs/REQUEST-DEADLINE.md).

## 0.1.4-preview.1

- Package an exact stable SDK10.0.404 `global.json` pin, disabling SDK
  roll-forward and prerelease selection. Keep current .NET10 LTS/C#14 and
  runtime10.0.15 servicing rather than migrate majors without a product need.
- Preserve all C# policy/tests, epoch behavior, retries, circuit transitions,
  replay-v1 and the four demo traces/HTML. No executable binaries are distributed.
- Maintenance validation: the local Ubuntu24.04 acceptance is 71 policy checks, 18 package safety tests, exact trace/HTML reproduction and package inspection; observed results are in the release notes. CI NOT_RUN per owner instruction;
  earlier Windows/Linux M1 results remain historical evidence. No new Windows
  support claim, infrastructure, package dependency or signing key is introduced.
- Source packages include31 tracked files plus the manifest. Update only existing
  artifact-version wiring; retain workflow triggers, caps, guards and permissions.
  Keep all earlier releases, tags, assets and signatures unchanged.

## 0.1.3-preview.1

- Add an explanatory stale-completion-ignored diagnostic with a lock-captured
  immutable circuit snapshot and callback outside the lock.
- Retain all 48 baseline checks and add 23 deterministic assertions across six
  bounded fixtures; Windows and Linux pass all 71 checks. Optional CreateNew
  C# evidence is capped at 32 KiB and identical on both systems.
- Preserve policy/admission/return/retry semantics, replay-v1 and the four demo
  traces/HTML. No new browser scenario or hosted deployment is introduced.
- Use unchanged sealed SDK10.0.404 inputs after actual own cgroup/Job and SDK0
  guards. Count raw/materialized SDK and all own temporary files in the expressly
  approved 4GiB limit; preserve CPU, memory, process, time and log limits.
- Extend only the source ZIP and exact size/hash-pinned SDK member inventory
  ceiling to the expressly approved 8MiB; all other file/member caps stay 2MiB.
  Both operating systems pass 18 packaging safety tests and produce equal bytes.
- Preserve earlier published assets, keys and signatures.

## 0.1.2-preview.1

- Reject dirty/untracked source and non-allowlisted, symlink or generated tracked
  files before packaging; package exact Git bytes with a source commit/tree and
  per-file manifest. Fixed stored ZIP entries reproduce across operating systems.
- Add bounded packaging safety checks and actual member-byte validation to both
  Windows and Linux CI. Preserve the original runtime, 48 checks and four traces.
- Add direct offline-HTML instructions and public-key/fingerprint, signature and
  checksum verification commands. No new executable binaries or hosted changes.
- Preserve all earlier release assets and signatures.

## Unreleased - documentation

- Clarify the source quick start and expected result, and link focused contribution guidance. Runtime behavior, release assets and recorded measurements are unchanged.


## 0.1.1-preview.1

- Raised small labels, metadata and diagnostic text to at least 15 px.
- Stacked the mobile dependency flow without changing its nodes or replay behavior.
- Preserved the original 0.1.0 release files and signatures.

## 0.1.0-preview.1

- Added a C# read-dependency policy with bounded retries and waiting timeouts.
- Added a monotonic circuit deadline, single recovery probe and epoch-protected
  completions.
- Added cancellation, payload-bound, concurrency and telemetry checks.
- Added four reproducible scenario traces and a self-contained browser replay.
- Added a Windows/Linux verification workflow. Runtime and publication results
  belong to the release receipt, not to this source changelog.
