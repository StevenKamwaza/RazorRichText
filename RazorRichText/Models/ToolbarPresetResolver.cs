namespace RazorRichText.Models
{
    public static class ToolbarPresetResolver
    {
        public static ToolbarGroups GroupsFor(ToolbarPreset preset) => preset switch
        {
            ToolbarPreset.Comment => ToolbarGroups.TextFormatting | ToolbarGroups.Links,
            ToolbarPreset.Chat => ToolbarGroups.TextFormatting | ToolbarGroups.Lists | ToolbarGroups.Links,
            ToolbarPreset.Blog => ToolbarGroups.TextFormatting | ToolbarGroups.HeadingStyles | ToolbarGroups.Lists
                                | ToolbarGroups.Links | ToolbarGroups.Images | ToolbarGroups.Blockquote
                                | ToolbarGroups.History | ToolbarGroups.ClearFormat,
            ToolbarPreset.Docs => ToolbarGroups.TextFormatting | ToolbarGroups.HeadingStyles | ToolbarGroups.Lists
                                | ToolbarGroups.Alignment | ToolbarGroups.Links | ToolbarGroups.Images
                                | ToolbarGroups.CodeBlocks | ToolbarGroups.Blockquote | ToolbarGroups.History
                                | ToolbarGroups.ClearFormat | ToolbarGroups.FindReplace,
            ToolbarPreset.Full => ToolbarGroups.All,
            _ => ToolbarGroups.TextFormatting | ToolbarGroups.Lists | ToolbarGroups.Links | ToolbarGroups.History
        };
    }
}
