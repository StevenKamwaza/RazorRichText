# RazorRichText 1.3.0

Released 18 September 2026.

## Highlights

- NuGet package icon (`logo.png`)
- Modern editor chrome: slash commands, selection bubble, Ghost / Plain / Themed appearances
- Full toolbar preset, find & replace (hidden until opened), status bar, autosave
- Tables, image resize, drag-and-drop upload, markdown-as-you-type
- Self-hosted hashed assets via `MapRazorRichTextAssets()`
- Optional modules: @mentions, snippets, AI rewrite URL, SignalR collab hub, email sanitizer profile
- Blazor `<RichTextEditor @bind-Value="…" />`
- SampleMVC studio playground for local testing

## Breaking / setup

- Call `app.MapRazorRichTextAssets()` if you use embedded CSS/JS (`UseEmbeddedAssets`, on by default).
- Default toolbar style is slash-first; use `ToolbarPreset.Full` and `ToolbarStyle.Standard` for a classic ribbon.

## Install

```bash
dotnet add package RazorRichText --version 1.3.0
```
