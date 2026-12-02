# DDD.Test

Test helpers for suites built on [DDD](../DDD), published to the private GitHub
feed. Like the `DDD` repository itself, this one holds several packages that
ship independently, so a unit test project never has to drag infrastructure in.

- **Target framework:** `net10.0`
- **Dependencies:** `DDD.Domain`, `DDD.Application`, `Utils`, `TUnit.Core`

## Packages

Only what needs a `DDD` type lives here. Helpers that depend on `Utils` alone, or on
no library at all — test data, the unit-of-work factory, the Postgres test database,
the Kafka snapshot stack, test authentication — are in
[Utils.Test](../Utils.Test), which this repository sits on top of the way `DDD` sits
on `Utils`.

| Package | Depends on | What it gives you |
| --- | --- | --- |
| **DDD.Test** | `DDD.Domain`, `DDD.Application`, TUnit | `EventsContainer<TEvent>` and a capturing dispatcher, the ambient/discarding event dispatchers that let suites run in parallel, `InMemoryDtoRepository<TDto, TKey>`, and the in-memory events unit of work and transaction scope. |
| **DDD.Test.AspNetCore** | `DDD.Test`, ASP.NET Core | the startup filter pointing the ambient dispatcher at the request's own host, so acceptance tests running a host each can run in parallel. |

Adding another one is a new project under `src/`, a `PackageVersion` entry and
one more `Pack` step in `.github/workflows/deploy-nuget.yml`.

## Layout

```
DDD.Test/
  Directory.Build.props        TargetFramework, LangVersion, Nullable, XML docs
  Directory.Packages.props     central package management
  nuget.config                 the private GitHub feed
  dotnet-tools.json            CSharpier
  DDD.Test.slnx
  src/DDD.Test/                           Events/, Persistence/
  src/DDD.Test.AspNetCore/
  tests/DDD.Test.Tests/                   one folder per module under Unit/
```

## Building & testing

```bash
# build
dotnet build DDD.Test.slnx

# unit tests (TUnit ships its own runner, so the suite runs as a program)
dotnet run --project tests/DDD.Test.Tests

# formatting
csharpier format .
```

## Test conventions

The suite follows the library convention, which differs from the one the
services use:

- `tests/DDD.Test.Tests` is a single project with `Unit/<Module>/` mirroring the
  package layout, the same way `DDD.Tests` does it
- one test class per type under test, named `{Type}Test`
- test methods are `Test{Member}_When{Condition}_Then{Expectation}`
- `[NotInParallel]` on any class touching static or ambient state, plus an
  `[After(Test)]` that resets it
- hand-written doubles in `TestDoubles/`, suffixed `Fake` or `Stub`; Moq only
  where an interface needs a one-off stub
- `_ = await Assert.That(x).IsEqualTo(y);` — awaited, result discarded
- lifecycle hooks are written `[Before(HookType.Test)]` / `[After(HookType.Test)]`
  rather than `[Before(Test)]`: inside this assembly the bare `Test` binds to the
  `DDD.Test` namespace, not to TUnit's hook type
