# RemoveBy

Mark code that is meant to go away, and get a compiler warning once it is due.

```csharp
[RemoveBy("2027-03-31", "One-off repair of orders broken by the March import")]
internal sealed class RepairImportedOrdersJob { ... }
```

From 31 March 2027 on, every build (local and CI) and the IDE report:

```
warning RB0001: Removal date 2027-03-31 has been reached: One-off repair of orders broken by the March import
```

Use it for one-off repair tools, migration shims, feature-flag fallbacks: anything whose removal you would otherwise
track with a `// TODO` or an `[Obsolete]` that nobody calls and so never warns.

## Install

Reference the package once, for example in `Directory.Build.props` so every project gets it:

```xml
<ItemGroup>
  <PackageReference Include="RemoveBy" Version="1.0.0" PrivateAssets="all" />
</ItemGroup>
```

It is a compile-time-only package (`DevelopmentDependency`):

- The attribute is `[Conditional]`, so the compiler drops every use of it: nothing is written to your assembly, and
  your assembly does not reference `RemoveBy.dll`.
- The package ships `RemoveBy.dll` as a reference assembly only, so it is not copied to your build or publish output.

Requires a C# compiler from Roslyn 4.8 or newer (Visual Studio 17.8+, .NET 8 SDK+).

## Usage

```csharp
using RemoveBy;

[RemoveBy("2027-03-31", "One-off data repair")]          // class, struct, interface, enum, delegate
internal sealed class RepairTool { }

internal class Service
{
    [RemoveBy(date: "2027-01-15", message: "Fallback until v2 API is live")]  // method, constructor, property, field
    public void LegacyPath() { }
}
```

- `date` is an ISO date, `yyyy-MM-dd`. It must be a constant (a literal or a `const string`).
- `message` is free text shown in the warning.
- The warning starts **on** the date itself, by the build machine's local date: "remove by 31 March" means it is due
  on 31 March.

## Diagnostics

| ID     | Default | When |
|--------|---------|------|
| RB0001 | Warning | Today is on or after the `[RemoveBy]` date. Reported on the attribute. |
| RB0002 | Warning | The date is not a valid `yyyy-MM-dd` date (or not a constant). Reported on the date argument. |

Change the severity in `.editorconfig` as with any analyzer:

```ini
[*.cs]
dotnet_diagnostic.RB0001.severity = error      # fail the build once code is overdue
dotnet_diagnostic.RB0002.severity = error
```

If you build with `TreatWarningsAsErrors` but do not want an overdue date to break the build, exempt it:

```xml
<WarningsNotAsErrors>$(WarningsNotAsErrors);RB0001</WarningsNotAsErrors>
```

### Note on incremental builds

Analyzers run when a project compiles. A project that is up to date and is not recompiled will not report a date
that passed since its last build until it is rebuilt or edited. CI builds from a clean checkout, and the IDE analyzes
live, so both pick it up.

## License

MIT
