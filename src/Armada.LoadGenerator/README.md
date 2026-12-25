# Armada Load Generator

Generates historical activity for screenshots, either into an initialized Armada database or through the Admiral's REST
API with a global admin session. Preview is the default; `--apply` writes synthetic records without dispatching any work.

```sh
dotnet run --project src/Armada.LoadGenerator -f net10.0 -- --help
```

It supports SQLite, PostgreSQL and REST targets, with configurable days, density, entropy and seed, and reproducible
profile files. Keep credentials outside the repository. For examples, chart coverage, retention and replay behavior, see
[Synthetic Activity](../../docs/SYNTHETIC_ACTIVITY.md).
