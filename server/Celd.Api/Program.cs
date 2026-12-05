using Celd.Api.Common;
using Celd.Api.Data;
using Celd.Api.Domain;
using Celd.Api.Features.Authentication;
using Celd.Api.Features.Catalog;
using Celd.Api.Features.Lending;
using Celd.Api.Features.Reservations;
using Celd.Api.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

var builder=WebApplication.CreateBuilder(args);
var databaseUrl = builder.Configuration["DATABASE_URL"];
var usePostgres = !string.IsNullOrWhiteSpace(databaseUrl);
if (builder.Configuration["VERCEL"] == "1" && !usePostgres)
    throw new InvalidOperationException("DATABASE_URL is required on Vercel; local SQLite is not persistent there.");
builder.Services.AddDbContext<CeldDbContext>(o =>
{
    if (usePostgres)
    {
        var uri = new Uri(databaseUrl!);
        var credentials = uri.UserInfo.Split(':', 2);
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host, Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = Uri.UnescapeDataString(credentials[1]),
            SslMode = SslMode.VerifyFull, MaxPoolSize = 10
        };
        o.UseNpgsql(connection.ConnectionString);
    }
    else o.UseSqlite(builder.Configuration.GetConnectionString("Celd") ??
        "Data Source=celd.db;Cache=Shared;Default Timeout=15");
});
if (usePostgres)
    builder.Services.AddDataProtection().SetApplicationName("CELD")
        .PersistKeysToDbContext<CeldDbContext>();
// Vercel terminates TLS at its managed ingress; only enable forwarded headers there.
if (builder.Configuration["VERCEL"] == "1")
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
        o.ForwardLimit = 1;
    });
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o=>
    {
        o.Cookie.Name="CELD.Session";
        o.Cookie.HttpOnly=true;
        o.Cookie.SameSite=SameSiteMode.Lax;
        o.Cookie.SecurePolicy=builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        o.ExpireTimeSpan=TimeSpan.FromHours(8);
        o.SlidingExpiration=false;
        o.Events.OnValidatePrincipal=SessionValidator.Validate;
        o.Events.OnRedirectToLogin=async ctx => { ctx.Response.StatusCode=401;
            await ApiErrors.Unauthenticated().ExecuteAsync(ctx.HttpContext); };
        o.Events.OnRedirectToAccessDenied=async ctx => { ctx.Response.StatusCode=403;
            await ApiErrors.Forbidden().ExecuteAsync(ctx.HttpContext); };
    });
builder.Services.AddAuthorization(options=>
{
    options.AddPolicy(Roles.Student,p=>p.RequireAuthenticatedUser().RequireRole(Roles.Student));
    options.AddPolicy(Roles.Staff,p=>p.RequireAuthenticatedUser().RequireRole(Roles.Staff));
});
builder.Services.AddAntiforgery(o=>{ o.HeaderName="X-CSRF-TOKEN"; o.Cookie.Name="CELD.Antiforgery";
    o.Cookie.HttpOnly=true; o.Cookie.SameSite=SameSiteMode.Lax;
    o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;
});
builder.Services.AddProblemDetails();

var app=builder.Build();
if (builder.Configuration["VERCEL"] == "1") app.UseForwardedHeaders();
app.UseExceptionHandler();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "same-origin";
    if (ctx.Request.Path.StartsWithSegments("/api"))
        ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
// NFR-SEC-002: validate CSRF token on EVERY unsafe /api action, including login/logout.
app.Use(async (ctx,next)=>
{
    if (ctx.Request.Path.StartsWithSegments("/api") &&
        !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) &&
        !HttpMethods.IsOptions(ctx.Request.Method))
    {
        var anti=ctx.RequestServices.GetRequiredService<IAntiforgery>();
        try { await anti.ValidateRequestAsync(ctx); }
        catch (AntiforgeryValidationException)
        {
            await ApiErrors.Invalid("CSRF verification failed. Reload the page and try again.").ExecuteAsync(ctx);
            return;
        }
    }
    await next();
});
// Lazy expiration: no background timer required on scaled/serverless hosting.
// GETs expose current availability; writes also recheck under the database lock.
app.Use(async (ctx, next) =>
{
    if (HttpMethods.IsGet(ctx.Request.Method) &&
        (ctx.Request.Path.StartsWithSegments("/api/equipment") ||
         ctx.Request.Path.StartsWithSegments("/api/reservations") ||
         ctx.Request.Path.StartsWithSegments("/api/staff/reservations")))
        await ReservationPolicy.Refresh(ctx.RequestServices.GetRequiredService<CeldDbContext>());
    await next();
});
app.MapAuth();
app.MapCatalog();
app.MapReservations();
app.MapLending();
app.MapGet("/api/health",()=>Results.Ok(new { status="healthy" }));
// Readiness checks a real application table; connection-only checks miss an uninitialized schema.
app.MapGet("/api/ready", async (CeldDbContext db, ILogger<Program> logger, CancellationToken ct) =>
{
    try
    {
        await db.EquipmentItems.AsNoTracking().Select(x => x.Id).Take(1).ToListAsync(ct);
        return Results.Ok(new { status = "ready" });
    }
    catch (Exception) when (!ct.IsCancellationRequested)
    {
        logger.LogWarning("Database readiness check failed.");
        return Results.Problem(statusCode:503, title:"Service unavailable", detail:"Database is not ready.");
    }
});
if (app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists)
    app.MapFallbackToFile("index.html");
// Provision the fresh hosted database explicitly once, not on every scaled instance.
if (!usePostgres || args.Contains("--initialize-database"))
    await DbInitializer.InitializeAsync(app.Services,app.Configuration);
if (args.Contains("--initialize-database")) return;
app.Run();

public partial class Program { }
