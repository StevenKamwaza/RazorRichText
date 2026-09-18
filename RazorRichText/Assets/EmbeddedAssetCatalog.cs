using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace RazorRichText.Assets
{
    public static class EmbeddedAssetCatalog
    {
        private static readonly Assembly Asm = typeof(EmbeddedAssetCatalog).Assembly;

        public static readonly Lazy<string> Css = new(() => Load("rte.css"));
        public static readonly Lazy<string> Js = new(() => Load("rte.js"));
        public static readonly Lazy<string> ModulesJs = new(() => Load("rte-modules.js"));

        public static string CssHash => Hash(Css.Value);
        public static string JsHash => Hash(Js.Value);
        public static string ModulesHash => Hash(ModulesJs.Value);

        public static string? TryGet(string fileName) => fileName.ToLowerInvariant() switch
        {
            "rte.css" => Css.Value,
            "rte.js" => Js.Value,
            "rte-modules.js" => ModulesJs.Value,
            _ => null
        };

        public static string ContentType(string fileName) =>
            fileName.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ? "text/css; charset=utf-8" :
            "application/javascript; charset=utf-8";

        private static string Load(string fileName)
        {
            var name = Asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Missing embedded asset " + fileName);
            using var stream = Asm.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private static string Hash(string content)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
            return Convert.ToHexString(bytes.AsSpan(0, 8)).ToLowerInvariant();
        }
    }
}
