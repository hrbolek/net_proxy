using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Transforms;   

var builder = WebApplication.CreateBuilder(args);

// 1) OIDC (WebApp) + tokeny pro volání downstream API
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;           // sezení
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;        // nepřihl. → OIDC redirect
    })
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"))
        .EnableTokenAcquisitionToCallDownstreamApi()  // token cache (per user) pro downstream
        .AddInMemoryTokenCaches()
    .Services
    .AddControllersWithViews()
    .AddMicrosoftIdentityUI(); // volitelné UI koncové body /signin-oidc apod.

builder.Services.AddAuthorization();

// 2) Strongly-typed options na downstream scopes (audience backendu)
builder.Services.Configure<DownstreamOptions>(builder.Configuration.GetSection("Downstream"));

// 3) YARP + transform: vlož do každého proxovaného requestu access token pro backend
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        builderContext.AddRequestTransform(async transformContext =>
        {
            var httpContext = transformContext.HttpContext;

            // vyžádej si access token pro downstream (On-Behalf-Of uživatele)
            var tokenAcquisition = httpContext.RequestServices.GetRequiredService<ITokenAcquisition>();
            var scopes = httpContext.RequestServices.GetRequiredService<IOptions<DownstreamOptions>>().Value.Scopes;

            // Získá (nebo z cache) access token pro dané scopes
            var accessToken = await tokenAcquisition.GetAccessTokenForUserAsync(scopes);

            // vlož Bearer pro backend
            transformContext.ProxyRequest.Headers.Remove("Authorization");
            transformContext.ProxyRequest.Headers.Add("Authorization", $"Bearer {accessToken}");
        });
    });

var app = builder.Build();

app.UseWebSockets();

// autentizace + autorizace MUSÍ být před MapReverseProxy
app.UseAuthentication();
app.UseAuthorization();

// health anonymně
app.MapGet("/", () => Results.Ok(new { status = "ok" }));

// 4) login/logout helpery (volitelné UX)
app.MapGet("/login", async (HttpContext ctx) =>
{
    await ctx.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme,
        new AuthenticationProperties { RedirectUri = "/" });
    return Results.Empty;
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme,
        new AuthenticationProperties { RedirectUri = "/" });
    return Results.Empty;
});

// 5) Vše ostatní přes reverzní proxy a jen pro přihlášené
app.MapReverseProxy().RequireAuthorization();

app.Run();

public sealed class DownstreamOptions
{
    public string[] Scopes { get; set; } = Array.Empty<string>(); // např. "api://<backend-app-id>/.default"
}
