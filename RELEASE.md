# RazorRichText 11.0.0

Released 13 December 2026.

## Highlights

- Multi-targets **.NET 8**, **.NET 10**, and **.NET 11** in one NuGet package
- Package metadata refreshed (title, description, discoverability tags)
- Publish workflow installs SDKs 8/10/11 and versions the package from the git tag
- SampleMVC updated to .NET 11
- HtmlSanitizer upgraded to **11.0.88** (addresses GHSA-464h-4j8h-q5mf)

## Breaking / setup

- No API breaking changes expected for typical MVC / Razor Pages consumers
- Consumers should use a TFM of `net8.0`, `net10.0`, or `net11.0`
- Continue calling `app.MapRazorRichTextAssets()` when using embedded CSS/JS (`UseEmbeddedAssets`, on by default)

## Cleanup

- Removed obsolete AspNetCore NuGet package references in favor of `Microsoft.AspNetCore.App` framework reference
- Removed unused `Models` draft project from the repository

## Install

```bash
dotnet add package RazorRichText --version 11.0.0
```
