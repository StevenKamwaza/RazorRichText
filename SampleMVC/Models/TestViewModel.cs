using RazorRichText.Models;
using RazorRichText.Services;

namespace SampleMVC.Models
{
    public class TestViewModel
    {
        [RichText]
        [RequiredRichText]
        public string Content { get; set; } = string.Empty;
    }
}
