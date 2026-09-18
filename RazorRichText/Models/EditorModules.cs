namespace RazorRichText.Models
{
    [Flags]
    public enum EditorModules
    {
        None = 0,
        Tables = 1 << 0,
        Mentions = 1 << 1,
        Snippets = 1 << 2,
        Collaboration = 1 << 3,
        Comments = 1 << 4,
        Ai = 1 << 5,
        All = ~0
    }
}
