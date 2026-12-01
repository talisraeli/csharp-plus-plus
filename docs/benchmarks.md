# Benchmarks

`benchmarks/Cspp.Benchmarks` uses [BenchmarkDotNet](https://benchmarkdotnet.org) to compare `Cspp.Results`
with other result libraries: FluentResults, ErrorOr, CSharpFunctionalExtensions, OneOf and Ardalis.Result. Each library
writes the same scenarios in its own idiomatic style, in `Libraries/`, and every failure carries a code and a message:

| Benchmark            | What it measures                                                                         |
|----------------------|------------------------------------------------------------------------------------------|
| `CreateBenchmarks`   | Creating a success or a failure, including the failure's error object.                   |
| `MatchBenchmarks`    | Reading an existing success or failure into a value.                                     |
| `PipelineBenchmarks` | Parse, `Bind` a validation step, `Map` and read the outcome, ending in success, a parse failure or a validation failure. Also runs the same steps with exceptions as a reference point. |
| `AsyncPipelineBenchmarks` | The Cspp.Results pipeline with an asynchronous parse step, chained on the `Task<Result<T>>`, against the synchronous pipeline. Cspp.Results only. |

`Cspp` is the baseline, so the `Ratio` column shows each library relative to it. `MatchBenchmarks` and
`PipelineBenchmarks` fail the run if the libraries don't all return the same value.

## Running

```sh
dotnet run -c Release --project benchmarks/Cspp.Benchmarks                         # pick interactively
dotnet run -c Release --project benchmarks/Cspp.Benchmarks -- --filter '*'         # run everything
dotnet run -c Release --project benchmarks/Cspp.Benchmarks -- --filter '*Pipeline*'
```

Results are written to `BenchmarkDotNet.Artifacts/`. BenchmarkDotNet 0.15 doesn't recognize the `net11.0` runtime, so
the project uses the 0.16 preview until a stable release supports it.

## Results

Mean time and allocated memory per operation, across three launches (`--launchCount 3`) on an Azure D4s_v6 VM (Intel
Xeon Platinum 8573C, 4 vCPUs), Debian 12, .NET 11.0.0, BenchmarkDotNet 0.16.0-preview.2. Differences under about 1 ns
are within noise: they change between launches and with the CPU, so run the benchmarks on your own hardware before
relying on small gaps.

**Pipeline** (parse, `Bind` validate, `Map`, read the outcome):

| Library                    | `42` (success)   | `abc` (parse fails) | `-5` (validation fails) |
|----------------------------|------------------|---------------------|-------------------------|
| Cspp.Results               | 10.8 ns, 0 B     | 13.0 ns, 32 B       | 15.4 ns, 32 B           |
| FluentResults              | 141 ns, 784 B    | 210 ns, 1048 B      | 292 ns, 1216 B          |
| ErrorOr                    | 10.7 ns, 0 B     | 18.7 ns, 88 B       | 21.3 ns, 88 B           |
| CSharpFunctionalExtensions | 14.0 ns, 0 B     | 14.2 ns, 32 B       | 16.6 ns, 32 B           |
| OneOf                      | 11.1 ns, 0 B     | 14.1 ns, 32 B       | 15.2 ns, 32 B           |
| Ardalis.Result             | 25.2 ns, 128 B   | 44.1 ns, 264 B      | 44.5 ns, 264 B          |
| Exceptions                 | 7.8 ns, 0 B      | 912 ns, 200 B       | 910 ns, 200 B           |

**Create** (a success, or a failure including its error object):

| Library                    | Success         | Failure         |
|----------------------------|-----------------|-----------------|
| Cspp.Results               | 1.78 ns, 0 B    | 6.17 ns, 32 B   |
| FluentResults              | 19.8 ns, 112 B  | 56.9 ns, 408 B  |
| ErrorOr                    | 1.55 ns, 0 B    | 12.0 ns, 88 B   |
| CSharpFunctionalExtensions | 1.32 ns, 0 B    | 5.19 ns, 32 B   |
| OneOf                      | 1.76 ns, 0 B    | 5.37 ns, 32 B   |
| Ardalis.Result             | 7.59 ns, 64 B   | 18.0 ns, 136 B  |

**Match** (read an existing result into a value):

| Library                    | Success         | Failure         |
|----------------------------|-----------------|-----------------|
| Cspp.Results               | 2.04 ns, 0 B    | 2.04 ns, 0 B    |
| FluentResults              | 17.9 ns, 96 B   | 17.0 ns, 88 B   |
| ErrorOr                    | 1.95 ns, 0 B    | 2.04 ns, 0 B    |
| CSharpFunctionalExtensions | 2.05 ns, 0 B    | 2.04 ns, 0 B    |
| OneOf                      | 2.04 ns, 0 B    | 2.06 ns, 0 B    |
| Ardalis.Result             | 1.76 ns, 0 B    | 1.55 ns, 0 B    |

**Async pipeline** (the pipeline above chained on a `Task<Result<T>>`, Cspp.Results only). `AsyncCompleted` parses
into a task that has already completed, so it measures only the task members; `Async` parses into a task that awaits
`Task.Yield()` first, so every later step runs as a continuation:

| Chain          | `42` (success)   | `abc` (parse fails) | `-5` (validation fails) |
|----------------|------------------|---------------------|-------------------------|
| Sync           | 10.6 ns, 0 B     | 13.4 ns, 32 B       | 15.4 ns, 32 B           |
| AsyncCompleted | 56.9 ns, 336 B   | 51.2 ns, 296 B      | 52.6 ns, 296 B          |
| Async          | 769 ns, 519 B    | 766 ns, 551 B       | 777 ns, 550 B           |

In short:

- In the pipeline, Cspp.Results is tied for the fastest result library on all three paths: ErrorOr and OneOf are within
  noise when nothing fails, OneOf on both failure paths and CSharpFunctionalExtensions when parsing fails. On a failure
  path Cspp.Results allocates only the 32 B `Failure`.
- Creating a failure takes about 6.2 ns, against 5.2 to 5.4 ns for CSharpFunctionalExtensions and OneOf with the same
  32 B; the gap is likely the `Failure` constructor's validation of its code and error.
- Creating a success takes under 2 ns in every library except FluentResults and Ardalis.Result, which allocate.
  Matching takes about 2 ns everywhere except FluentResults, which allocates on every read.
- Exceptions are cheapest when nothing fails, because there is no wrapper, but about 60 to 70 times slower than
  Cspp.Results when something does.
- Chaining on a task adds about 37 to 46 ns and about 300 B, one task per step, to a three-step chain. When a step
  really waits, resuming after the wait costs far more than the task members.
