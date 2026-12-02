---
name: modern-dotnet
description: Use when writing or reviewing C# in MonadicTypes.NET - a new member, overload, extension, async helper, collection or text routine, or a review of someone else's - to match the C# 14 idioms the library already uses and to pick the efficient .NET 10 / .NET 11 API (spans, SearchValues, ValueTask fast paths, pooling) instead of a slower convenient one, while keeping one source compiling for net10.0 and net11.0.
---

# Modern .NET in MonadicTypes.NET

The full guide is `docs/coding-style.md`; this is the part most often got wrong. `AGENTS.md` wins any
disagreement. Match the nearest existing member before inventing a shape.

## Rules most often broken
- **A lambda that captures nothing is `static`; one that needs a value uses the caller-state overload**
  (`Map(state, static (value, state) => ...)`). A capture allocates on every call, and
  `ShippingAssemblyTests` fails on a closure in a runtime package. (Sections 4, 6.)
- **A new delegate-taking operation ships its caller-state overload too**, state before the callback.
  Callable-struct forms only with a benchmark. (Section 6.)
- **Every read of a `Result` keeps the `_ => throw UninitializedResult()` arm**: `default(Result)` is
  invalid, and a missing arm makes it look like success. (Section 7.)
- **No LINQ, boxing, `params` array or interface dispatch on a success path.** Exact-size arrays, explicit
  loops, `IReadOnlyList<T>`/`ReadOnlySpan<T>` inputs. (Sections 10, 16.)
- **Async helpers return `ValueTask`, check `IsCompletedSuccessfully` first, and `ConfigureAwait(false)`
  every await.** (Section 9.)
- **Throw only for broken preconditions, through a `NoInlining` helper**, and list it in `<exception>`.
  (Section 8.)
- **New extensions are C# 14 `extension(...)` blocks with an `in` receiver for structs.** Do not add `in`
  to a class parameter. (Section 4.)
- **XML on every new public member**: summary, params, returns, exceptions, `<example><code>`. (Section 13.)

## Prefer X over Y
Checked against SDK 11.0.100 on 2026-12-02; re-check when `global.json` moves. Gains are reasoned or cited
unless `benchmarks/baseline.md` records them. Detail and the "used here" column: section 11.

| Prefer | Over | When | Available |
| --- | --- | --- | --- |
| `SearchValues<T>` in a `static readonly` field + `IndexOfAny`/`ContainsAny` | `char[]` sets, `IndexOf` loops | scanning for a fixed set | net10.0 + net11.0 |
| span `Split`/`IndexOfAny`/`Count` (`MemoryExtensions`) | `string.Split`, `Substring` | parsing slices you do not keep | both |
| `"..."u8`, `Ascii`, `Utf8` | `Encoding.UTF8.GetBytes` on a constant | fixed UTF-8 | both |
| `ISpanFormattable.TryFormat`, `string.Create` with a known length | concatenation, `StringBuilder` | building a string on a repeated path | both |
| `CompositeFormat.Parse` once | `string.Format` with a literal | a reused format | both |
| `FrozenDictionary` / `FrozenSet` | `Dictionary` / `HashSet` | build once, read many | both |
| `GetAlternateLookup<ReadOnlySpan<char>>()` | `span.ToString()` before lookup | span keys into a string-keyed table | both |
| `CollectionsMarshal.AsSpan` / `GetValueRefOrAddDefault` / `SetCount` | indexer loops, lookup + store | measured hot loops only; refs die on the next mutation | both |
| `stackalloc` up to ~2 KiB, else `ArrayPool<T>.Shared` (return in `finally`) | `new T[n]` scratch | temporary buffers | both |
| `params ReadOnlySpan<T>` | `params T[]` | variadic hot-path member | both (C# 13) |
| `System.Threading.Lock` | `lock (object)` | mutual exclusion | both |
| `TimeProvider` | `DateTime.UtcNow` | time a test must control | both |
| `ValueTask` + completed fast path | `Task` | async helpers | both |
| `Task.WhenEach` | `WhenAny` loop | consume as completed | both |
| `Base64Url` | Base64 + `Replace` | URL-safe encoding | both |
| `[]`, `[.. x]` collection expressions | `new List<T>()` + `Add`, `Array.Empty<T>()` | exact target type | both |
| span `Min`/`Max`, `ContainsAnyWhiteSpace`, `ToLowerOrdinal`, `Utf16.IsValid`, `Base64.EncodeToString`, `EqualityComparer<T>.Create(keySelector)` | manual loops, `ToLowerInvariant`, `Convert.ToBase64String`, comparer classes | as named | **net11.0 only** |

## Traps
- **One source, two frameworks.** A net11.0-only API needs `#if NET11_0_OR_GREATER` with an equivalent
  net10.0 path, justified by a measured hot-path benefit, with both paths tested; otherwise it waits.
  Every recorded benchmark is .NET 10, so a .NET 11 gain must be measured before it is claimed.
- **C# is pinned to 14** (`docs/adr/0003-runtime-packages-multi-target-with-csharp-14-pinned.md`). Union types compile only on net11.0 with C# 15, and
  runtime async (`runtime-async=on`) fails on net10.0 as a preview feature. Neither is enabled here.
- **The 11.0.0 reference pack's XML docs are identical to 10.0.11's.** Diff assemblies, not XML, to find new
  APIs.
- **Do not refactor working core code toward a new idiom.** The union-type redesign will replace it; change
  only what the task needs.
- **No reflection, `dynamic`, `Expression` or runtime code generation**: `BannedSymbols.txt`, the trim
  analyzers and `ShippingAssemblyTests` all fail it.

## Before calling it done
Build `-c Release --no-incremental` with 0 warnings, run the affected tests (both frameworks run by default),
and for a success-path change run the allocation tests in `tests/MonadicTypes.Architecture.Tests`
(`performance` skill for benchmarks).
