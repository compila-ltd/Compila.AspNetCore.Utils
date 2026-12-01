# Compila.AspNetCore.Utils

ASP.NET Core utils for Compila Development. See the [package README](Compila.AspNetCore.Utils/README.md) for the API.

## Branches and versions

| Branch            | Target framework | Package versions | Compila.Net.Utils |
|-------------------|------------------|------------------|-------------------|
| `master`, `net10` | .NET 10          | `1.10.x`         | `1.10.x`          |
| `net9`            | .NET 9           | `1.1.x`          | `1.1.x`           |
| `net8`            | .NET 8           | `1.0.x`          | `1.0.x`           |

## Build and test

```bash
dotnet build
dotnet test
```

`global.json` enables Microsoft Testing Platform for `dotnet test` (required by xUnit v3 on .NET 10 SDK and later). Persistence tests use SQLite in memory.

## Releasing to NuGet.org

The git tag defines the published version:

1. Optionally update `<Version>` in `Compila.AspNetCore.Utils/Compila.AspNetCore.Utils.csproj` (used for local builds; the workflow warns if it differs from the tag).
2. Create and push a tag `v<major>.<minor>.<patch>` (e.g. `v1.10.1`) on the right branch. This builds, validates and tests the package.
3. Publish a GitHub Release for that tag. This runs the workflow again and pushes the package to NuGet.org using Trusted Publishing (OIDC): it needs a Trusted Publishing policy on nuget.org for this repository and `publish-nugetorg.yml`, and the `NUGET_USER` secret (nuget.org profile name).
