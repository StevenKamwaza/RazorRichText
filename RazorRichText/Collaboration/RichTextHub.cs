using Microsoft.AspNetCore.SignalR;

namespace RazorRichText.Collaboration
{
    /// <summary>
    /// Optional SignalR hub. Map with <c>app.MapHub&lt;RichTextHub&gt;("/hubs/rte")</c>
    /// and set <c>rte-collab-url</c>. Not loaded unless that URL is set.
    /// </summary>
    public sealed class RichTextHub : Hub
    {
        public Task BroadcastHtml(string html) =>
            Clients.Others.SendAsync("rteDelta", html);
    }
}
