using RazorRichText.Extensions;
using RazorRichText.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorRichText(opts =>
{
    opts.DefaultHeight = 420;
    opts.AutoIncludeScripts = false;
    opts.UseEmbeddedAssets = true;
    opts.DefaultPreset = ToolbarPreset.Full;
    opts.DefaultToolbarStyle = ToolbarStyle.Standard;
    opts.DefaultAppearance = EditorAppearance.Themed;
    opts.DefaultPlaceholder = "Start writing…";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorRichTextAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
