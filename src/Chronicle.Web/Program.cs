using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.EntityFrameworkCore;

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
builder.Services.AddRazorPages()
    .AddRazorPagesOptions(o =>
    {
        o.Conventions.AuthorizeFolder("/");
        o.Conventions.AllowAnonymousToFolder("/Account");
    });

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(DatabaseOptions.SectionName));

builder.Services.AddChronicleDatabase(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
builder.Services.AddScoped<ICurrentWorkspaceAccessor, CurrentWorkspaceAccessor>();
builder.Services.AddScoped<ICurrentBookAccessor, CurrentBookAccessor>();

builder.Services.Configure<AuthenticationOptions>(
    builder.Configuration.GetSection(AuthenticationOptions.SectionName));

builder.Services.AddChronicleAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
    options.AddPolicy("Admin", policy => policy.RequireClaim("admin", "true")));

builder.Services.AddScoped<IUserProvisioningService, UserProvisioningService>();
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
