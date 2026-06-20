using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true; // E-Mail-Verifizierung aktiviert
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Admin/Login";
    options.LogoutPath = "/Admin/Logout";
    options.AccessDeniedPath = "/Admin/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Services
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<ITournamentBracketService, TournamentBracketService>();
builder.Services.AddScoped<ITournamentPhaseService, TournamentPhaseService>();

// Tournament Format Strategies
builder.Services.AddScoped<ITournamentFormatStrategy, SingleEliminationStrategy>();
builder.Services.AddScoped<ITournamentFormatService, TournamentFormatService>();

builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IMatchCheckInService, MatchCheckInService>();
builder.Services.AddScoped<ICheckInTokenService, CheckInTokenService>();
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.AddHttpContextAccessor();

// E-Mail-Service mit Options Pattern
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.AddScoped<IEmailService, EmailService>();

// reCAPTCHA-Service mit Options Pattern und HttpClient
builder.Services.Configure<RecaptchaOptions>(builder.Configuration.GetSection(RecaptchaOptions.SectionName));
builder.Services.AddHttpClient<IRecaptchaService, RecaptchaService>();

// Discord-Service mit Options Pattern und HttpClient
builder.Services.Configure<DiscordOptions>(builder.Configuration.GetSection(DiscordOptions.SectionName));
builder.Services.AddHttpClient(); // HttpClientFactory registrieren
builder.Services.AddScoped<IDiscordNotificationService, DiscordNotificationService>();

// Notification-Service mit Deduplizierung
builder.Services.AddScoped<INotificationService, NotificationService>();

// Notification Background Service
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection(NotificationOptions.SectionName));
builder.Services.AddHostedService<NotificationBackgroundService>();

// Riot Games API Service mit Options Pattern und HttpClient
builder.Services.Configure<RiotApiOptions>(builder.Configuration.GetSection("RiotApi"));
builder.Services.AddHttpClient<IRiotApiService, RiotApiService>();
builder.Services.AddScoped<PlayerRiotDataUpdater>();

// Rate Limiting für Check-in-Endpunkte
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<Microsoft.AspNetCore.Http.HttpContext, string>(context =>
    {
        // Check-in-Endpunkte beschränken
        if (context.Request.Path.StartsWithSegments("/check-in"))
        {
            return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 10,
                    QueueLimit = 0
                });
        }
        return System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter<string>("default");
    });
});

var app = builder.Build();

// Initialize database and seed data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        
        // Ensure database is created
        context.Database.EnsureCreated();
        
        // Seed Identity (Roles and Admin)
        var identitySeeder = services.GetRequiredService<IdentitySeeder>();
        await identitySeeder.SeedAsync();
        
        // Seed tournament data
        var seeder = services.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ein Fehler ist beim Erstellen/Seeden der Datenbank aufgetreten.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

// Handle 404 errors
app.UseStatusCodePagesWithReExecute("/NotFound");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
