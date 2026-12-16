# Contributing to Enumbrella

Thanks for your interest in Enumbrella.

## Ways to contribute

- **Report a bug** in an [issue](https://github.com/Nosgard/Enumbrella/issues). Include the Enumbrella version or commit, the `Microsoft.AspNetCore.OpenApi` version, and a minimal app or steps that reproduce the problem.
- **Ask a question** or **suggest a feature** in an issue.
- **Report a security vulnerability** privately as [SECURITY.md](SECURITY.md) describes, not in an issue.
- **Send a pull request** with a fix or a documentation change.

## Development workflow

1. Install a .NET SDK that matches [`global.json`](global.json).
2. Fork the repository and create a branch from `main`, for example `fix/<short-name>`.
3. Make your change, with tests if it changes behavior.
4. Run `dotnet format` and `dotnet test` in the repository root.
5. Open a pull request against `main`. Say what changes and why, and link the issue if there is one.

For a larger change, open an issue before you start. A pull request can only be merged after the `build` check passes.

## Commit messages

Each pull request lands on `main` as one squashed commit whose first line holds the title and number of the pull request. Please write the title in the [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) form, like these titles from the history:

```text
feat(sample): add the Scalar API reference at /scalar
fix: skip custom-converter enums and name property string values
test: cover string enums with naming policies and renamed members
```

No check enforces the form.

## Code style

- [`.editorconfig`](.editorconfig) sets the style rules, and `dotnet format` applies them. The `build` check does not run it, so run it before you push.
- Match the existing code: file-scoped namespaces and lines of at most 100 characters.

## Code standards

- Nullable reference types are on.
- Compiler warnings and CA analyzer warnings fail the build.
- A public type or member in `src/Enumbrella` without an XML documentation comment fails the build.

## Tests

- A pull request that changes behavior comes with tests for the change.
- The tests live in `tests/Enumbrella.Tests` and use xUnit v3.
- [`TestApi`](tests/Enumbrella.Tests/TestApi.cs) starts an app on an in-memory test server with the OpenAPI options you pass and fetches its OpenAPI document. All test classes use it.
- Name a test `Unit_Scenario_Expectation` and mark its steps with `// Given:`, `// When:` and `// Then:` comments, like this test from [`NullableEnumTests.cs`](tests/Enumbrella.Tests/NullableEnumTests.cs):

  ```csharp
  [Fact]
  public async Task AddEnumDescriptions_NullablePropertyAlone_ListsValuesOnComponent()
  {
      // Given: a nullable property as the only use of OrderStatus
      await using var host = await TestApi.Start<NullableStatusResponse>(TestApi.Register);

      // When: the document is generated
      var document = await TestApi.Fetch(host);

      // Then: the component lists the values, both name lists and the descriptions
      TestApi.AssertOneStatusComponent(document);
  }
  ```

## Packages

- Put the version of a new package in [`Directory.Packages.props`](Directory.Packages.props). A `Version` on the `PackageReference` fails the restore.
- [`nuget.config`](nuget.config) only allows packages from NuGet.org whose owner it lists: Microsoft, xunit and Scalar. A package from any other owner fails the restore.
- After you add or update a package, commit the changed `packages.lock.json` files, or the `build` check fails.
