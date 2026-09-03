using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Threading.RateLimiting;

// QuestPDF Community licence (free for this use); required before any PDF is generated.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// `dotnet run -- hash-password [password]` prints a hash for Authentication:LocalAdmin:PasswordHash.
if (args.Length > 0 && string.Equals(args[0], "hash-password", StringComparison.OrdinalIgnoreCase))
{
    var password = args.Length > 1 ? args[1] : ReadHiddenInput("Password: ");
    if (string.IsNullOrWhiteSpace(password))
    {
        Console.Error.WriteLine("No password supplied.");
        return 1;
    }

    Console.WriteLine(PasswordHasher.Hash(password));
    return 0;
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Authorization is opt-out: every page requires a signed-in user unless marked [AllowAnonymous].
// (Account pages are marked individually rather than via a folder convention, because Manage/Delete
// under that same folder must require sign-in.)
builder.Services.AddRazorPages()
    .AddRazorPagesOptions(o =>
    {
        o.Conventions.AuthorizeFolder("/");
        // Covers sign-in, OAuth callback and provisioning, since they all live under /Account.
        o.Conventions.AddFolderApplicationModelConvention("/Account", model =>
            model.EndpointMetadata.Add(new EnableRateLimitingAttribute("account")));
    });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// No specific reverse proxy is known yet, so KnownNetworks/KnownProxies are cleared to trust
// forwarded headers from any upstream. Restrict these once the real deployment topology is known,
// or an attacker on the same network could spoof X-Forwarded-For/-Proto.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(DatabaseOptions.SectionName));

builder.Services.AddChronicleDatabase(builder.Configuration);

// Persisted in the database (rather than the default local key ring under the profile/user-data
// folder) so keys survive container restarts/redeploys and are shared across instances; otherwise
// every restart invalidates all auth cookies and breaks in-flight OAuth correlation.
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<AppDbContext>()
    .SetApplicationName("Chronicle");

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
builder.Services.AddScoped<ICurrentWorkspaceAccessor, CurrentWorkspaceAccessor>();
builder.Services.AddScoped<ICurrentBookAccessor, CurrentBookAccessor>();

builder.Services.Configure<WorkspaceLimitsOptions>(
    builder.Configuration.GetSection(WorkspaceLimitsOptions.SectionName));

builder.Services.Configure<AuthenticationOptions>(
    builder.Configuration.GetSection(AuthenticationOptions.SectionName));

builder.Services.AddChronicleAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
    options.AddPolicy("Admin", policy => policy.RequireClaim("admin", "true")));

builder.Services.AddScoped<IUserProvisioningService, UserProvisioningService>();
builder.Services.AddScoped<IAccountDeletionService, AccountDeletionService>();
// Singleton: it holds the break-glass account's failed-attempt counter for the process lifetime.
builder.Services.AddSingleton<ILocalAdminAuthenticator, LocalAdminAuthenticator>();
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

// SQLite only: WAL lets readers and a writer proceed concurrently, cutting down on SQLITE_BUSY
// under concurrent access. It's sticky in the database file once set, so running this on every
// startup is redundant after the first time, but harmless, and keeps a freshly-created file correct.
// SQLite remains supported for the single-user/desktop and local-dev path; Postgres is recommended
// for any deployment with concurrent authors (see README).
var databaseOptions = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
if (databaseOptions.Provider == DatabaseProvider.Sqlite)
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
}

// Configure the HTTP request pipeline.
// Must run before anything that inspects the scheme/host (HSTS, HTTPS redirection, auth), so those
// see the original client-facing values instead of the reverse proxy's.
app.UseForwardedHeaders();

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

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();

return 0;

static string ReadHiddenInput(string prompt)
{
    Console.Write(prompt);
    var input = new System.Text.StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return input.ToString();
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (input.Length > 0)
            {
                input.Length--;
            }
            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            input.Append(key.KeyChar);
        }
    }
}
