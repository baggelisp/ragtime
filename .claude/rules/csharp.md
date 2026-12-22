# C# conventions

## Structure

- One folder per feature. Endpoints live in `<Feature>Endpoints.cs` as a
  `Map<Feature>Endpoints` extension; handlers are private static methods.
- One public type per file. Classes are `sealed` unless they are inherited.
- Constructor injection with primary constructors.
- Endpoints return `TypedResults`. Expected failures are `ProblemDetails` with a
  stable snake_case `code` extension (see `ApiProblem`); the front end
  translates the code, so never rely on the text.

## Naming

- `Is*` / `Has*` for booleans, `Decide*` for value resolvers (`OrNull` suffix
  when they can return nothing), `Check*OrThrow` for guards.
- Full words, no abbreviations, no single letters in lambdas.
- No magic strings or numbers: a named `const` at the top of the type, or an
  options class when a deployment may change it.

## Control flow

- Guard clauses return early; the happy path is the last statement.
- Positive conditions first when branching between success and failure.
- When an expression spans lines, the operator starts the continuation line.
- The main work stays in the main method. Helpers take the side concerns.
- More than two real inputs (not counting services and the
  `CancellationToken`) become one record.
- Per-variant behaviour lives in one registry keyed by the enum, not in
  scattered `== Variant` checks.
- Absent values are `null`, never `""` or `0`. The front end decides how to
  show them.

## Data

- Every async call takes and passes the `CancellationToken`.
- Reads use `AsNoTracking` or project to a record.
- Time comes from `TimeProvider`.
- Schema changes are EF migrations; never edit a merged one.

## Tests

- xUnit v3. Names read as sentences: `Splits_long_text_with_overlap`.
- Logic without I/O: `Ragtime.UnitTests`. Anything touching SQL or HTTP:
  `Ragtime.IntegrationTests`, against a real SQL Server. Fake only the model,
  behind `IChatClient` / `IEmbeddingGenerator`.
