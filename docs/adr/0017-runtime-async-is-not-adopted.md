# 0017. Runtime async is not adopted

- Status: Accepted
- Date: 2026-12-04

## Context

.NET 11 can compile an `async` method as *runtime async*: the runtime suspends and resumes it, and the compiler
builds no state machine (`<Features>runtime-async=on</Features>`). It was the one .NET 11 runtime feature the
adoption survey (2026-12-03) put forward for `MonadicTypes.Async`, the package that consists of async methods, and
an application that depends on this library has adopted it for its own code.

Turned on for `net11.0`, it works as described: the 19 async methods in `MonadicTypes.Async` compile with the
runtime's async flag and the 19 state-machine types disappear; the suite passes. The question is cost.

Measured on 2026-12-04 (.NET 11.0.0, Windows 11, Release, tiered compilation off): a throwaway console app awaited
each operation on a *pending* `ValueTask<Result<int, string>>` 20,000 times after a 2,000-call warm-up and divided
`GC.GetTotalAllocatedBytes(precise: true)` by the count, subtracting what producing the pending task costs alone.
Bytes the operation adds per call:

| Library compiled as | Consumer compiled as | `Map` | `MapAsync` | `BindAsync` |
|---|---|---:|---:|---:|
| state machines (today) | state machines | 179 | 195 | 210 |
| runtime async | state machines | 217 | 226 | 218 |
| state machines (today) | runtime async | 180 | 195 | 210 |
| runtime async | runtime async | 290 | 296 | 289 |

The completed fast path allocates 0 B either way, because it never suspends
([0006](0006-success-paths-allocate-zero-bytes.md)).

## Decision

The library's async methods stay compiled as state machines on every target framework. Runtime async is not
enabled for any shipping project.

## Consequences

- A pending operation keeps today's cost, which is lower than runtime async's by 8 to 110 B per call depending on
  the operation and on how the consumer is compiled. A consumer that adopts runtime async for its own code pays
  nothing extra for this library staying on state machines (the third row matches the first).
- The architecture rules keep recognising async methods by their state machine; nothing in them needs to learn
  the runtime's async flag while no shipping assembly carries it.
- **Re-measure trigger:** a .NET runtime release that changes runtime-async allocation, or a request to adopt it
  for a reason other than allocation. Repeat the table above with the same method; adopt only if no operation
  allocates more than it does as a state machine.
