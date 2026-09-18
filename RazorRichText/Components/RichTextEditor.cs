using System.Collections.Concurrent;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using RazorRichText.Models;
using RazorRichText.Services;

namespace RazorRichText.Components
{
    /// <summary>
    /// Blazor wrapper: <c>&lt;RichTextEditor @bind-Value="html" /&gt;</c>
    /// </summary>
    public sealed class RichTextEditor : ComponentBase, IAsyncDisposable
    {
        private static readonly ConcurrentDictionary<string, Func<string, Task>> Handlers = new();

        [Inject] private IEditorRenderService RenderService { get; set; } = default!;
        [Inject] private IJSRuntime Js { get; set; } = default!;

        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }
        [Parameter] public string? Name { get; set; }
        [Parameter] public string? EditorId { get; set; }
        [Parameter] public ToolbarPreset Preset { get; set; } = ToolbarPreset.Blog;
        [Parameter] public EditorAppearance Appearance { get; set; } = EditorAppearance.Themed;
        [Parameter] public int Height { get; set; } = 280;
        [Parameter] public string? Placeholder { get; set; }

        private string _id = "rte_blazor";
        private MarkupString _markup;
        private bool _wired;

        protected override void OnParametersSet()
        {
            _id = string.IsNullOrWhiteSpace(EditorId) ? "rte_blazor_" + Guid.NewGuid().ToString("N")[..8] : EditorId;
            Handlers[_id] = html =>
            {
                Value = html;
                return ValueChanged.InvokeAsync(html);
            };
            var opts = new RichTextEditorOptions
            {
                Id = _id,
                Name = Name ?? "Value",
                Value = Value,
                Preset = Preset,
                Appearance = Appearance,
                Height = Height,
                Placeholder = Placeholder ?? "Start typing…",
                OnChangeCallback = "__rteBlazor_" + _id
            };
            _markup = new MarkupString(RenderService.Render(opts, viewContext: null));
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_wired) return;
            _wired = true;
            var cb = "__rteBlazor_" + _id;
            await Js.InvokeVoidAsync("eval",
                "window['" + cb + "']=function(html){DotNet.invokeMethodAsync('RazorRichText','NotifyRichText','" + _id + "',html);}");
        }

        [JSInvokable]
        public static Task NotifyRichText(string id, string html) =>
            Handlers.TryGetValue(id, out var handler) ? handler(html) : Task.CompletedTask;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
            => builder.AddContent(0, _markup);

        public ValueTask DisposeAsync()
        {
            Handlers.TryRemove(_id, out _);
            return ValueTask.CompletedTask;
        }
    }
}
