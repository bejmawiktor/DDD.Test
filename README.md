# DDD.Test

Test helpers for suites built on [DDD](../DDD), published to the private GitHub
feed. Like the `DDD` repository itself, this one holds several packages that
ship independently, so a unit test project never has to drag infrastructure in.

- **Target framework:** `net10.0`
- **Dependencies:** `DDD.Domain`, `DDD.Application`, `Utils`, `TUnit.Core`

## Packages

`src/DDD.Test` is the only project so far, holding `Events/` and `Persistence/`.
The rest of the family is planned along the same split the `DDD` packages already
follow — the core package stays free of a bus, a database driver and ASP.NET Core:

| Package | Depends on | What it gives you |
| --- | --- | --- |
| **DDD.Test** | `DDD.Domain`, `DDD.Application`, TUnit | `EventsContainer<TEvent>` and a capturing dispatcher, the ambient/discarding event dispatchers that let suites run in parallel, `InMemoryDtoRepository<TDto, TKey>` and in-memory unit-of-work / transaction-scope bases. |
| **DDD.Test.AspNetCore** | ASP.NET Core | `TestAuthenticationHandler` (bearer token as the acting user), `ProblemDetails` assertions, the startup filter pointing the ambient dispatcher at the request's own host, a `TestWebApplicationFactory<TProgram>` base. |
| **DDD.Test.Persistence.Postgres** | Testcontainers, Npgsql, EF Core | a Postgres test database: container with the data directory in memory, a template built once and cloned per test, connection-string building, pool clearing. |
| **DDD.Test.Messaging.Kafka** | Confluent.Kafka, Wolverine | the snapshot stack (`SnapshotsContainer`, `SnapshotsPublisher` and their builders, `PublishedSnapshot`), fresh topic and consumer group per test. |

Adding one of them is a new project under `src/`, a `PackageVersion` entry and
one more `Pack` step in `.github/workflows/deploy-nuget.yml`.

## Layout

```
DDD.Test/
  Directory.Build.props        TargetFramework, LangVersion, Nullable, XML docs
  Directory.Packages.props     central package management
  nuget.config                 the private GitHub feed
  dotnet-tools.json            CSharpier
  DDD.Test.sln
  src/DDD.Test/
  tests/DDD.Test.Tests/        one folder per module under Unit/
```

## Building & testing

```bash
# build
dotnet build DDD.Test.sln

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
