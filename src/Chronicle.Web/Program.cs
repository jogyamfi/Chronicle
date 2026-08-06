using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.EntityFrameworkCore;

// QuestPDF Community licence (free for this use); required before any PDF is generated.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(DatabaseOptions.SectionName));

builder.Services.AddChronicleDatabase(builder.Configuration);

builder.Services.AddSingleton<IMarkdownService, MarkdownService>();
builder.Services.AddScoped<ICoverImageService, CoverImageService>();
builder.Services.AddScoped<IBinderService, BinderService>();
builder.Services.AddScoped<IEntityTagService, EntityTagService>();
builder.Services.AddScoped<ISceneLinkService, SceneLinkService>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddScoped<ISnapshotService, SnapshotService>();
builder.Services.AddScoped<IStatsService, StatsService>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.Configure<BackupOptions>(builder.Configuration.GetSection("Backup"));
builder.Services.AddHostedService<DatabaseBackupService>();
// Allow HTMX requests to supply the anti-forgery token via a request header.
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Render the friendly Error page for 404s and other status codes.
app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
