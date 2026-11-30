using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);
var authority = builder.Configuration["Keycloak:Authority"] ?? "http://localhost:8080/realms/college-realm";
var clientId = builder.Configuration["Keycloak:ClientId"] ?? "college-app";
var clientSecret = builder.Configuration["Keycloak:ClientSecret"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "KeycloakDemo.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.Redirect("/access-denied");
        return Task.CompletedTask;
    };
})
.AddOpenIdConnect(options =>
{
    options.Authority = authority;
    options.ClientId = clientId;
    if (!string.IsNullOrWhiteSpace(clientSecret)) options.ClientSecret = clientSecret;
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = true;
    options.MapInboundClaims = false;
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.ClaimActions.MapUniqueJsonKey("preferred_username", "preferred_username");
    options.ClaimActions.MapUniqueJsonKey("email", "email");
    options.ClaimActions.MapJsonKey("groups", "groups");
    options.TokenValidationParameters.NameClaimType = "preferred_username";
    options.TokenValidationParameters.RoleClaimType = "groups";
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StudentOnly", policy => policy.RequireClaim("groups", "/Students"));
    options.AddPolicy("TeacherOnly", policy => policy.RequireClaim("groups", "/Teachers"));
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim("groups", "/Admins"));
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

const string css = """
:root{font-family:Inter,Segoe UI,Arial,sans-serif;color:#182230;background:#f4f7fb;font-synthesis:none}*{box-sizing:border-box}body{margin:0}.top{background:#14263d;color:#fff;padding:18px max(24px,calc((100% - 1040px)/2));display:flex;justify-content:space-between;align-items:center}.brand{font-weight:700;letter-spacing:.2px}.top a{color:#e9f1ff;text-decoration:none;margin-left:18px}.wrap{max-width:1040px;margin:52px auto;padding:0 24px}.hero,.card{background:#fff;border:1px solid #e2e9f2;border-radius:16px;padding:30px;box-shadow:0 8px 24px #14263d0a}.hero{background:linear-gradient(120deg,#fff,#eef5ff)}h1{font-size:clamp(30px,5vw,44px);line-height:1.12;margin:10px 0 14px}.muted{color:#5b6878;line-height:1.65}.eyebrow{color:#2563eb;text-transform:uppercase;font-size:12px;font-weight:700;letter-spacing:1.3px}.btn{display:inline-block;background:#2563eb;color:#fff!important;text-decoration:none;padding:12px 18px;border-radius:9px;font-weight:650;margin-top:10px}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:16px;margin-top:22px}.card h2{margin:4px 0 8px;font-size:20px}.tag{display:inline-block;border-radius:999px;background:#eaf1ff;color:#1949a8;padding:6px 10px;font-size:12px;font-weight:700}.detail{padding:12px 0;border-bottom:1px solid #edf0f5;overflow-wrap:anywhere}.detail:last-child{border:0}.footer{color:#7a8796;font-size:13px;margin:22px 0}@media(max-width:600px){.top{align-items:flex-start;gap:8px;flex-direction:column}.top a{margin:0 14px 0 0}.wrap{margin:28px auto}.hero,.card{padding:22px}}
""";

string Page(string title, string body, ClaimsPrincipal? user = null)
{
    var nav = user?.Identity?.IsAuthenticated == true
        ? $"<a href='/profile'>Dashboard</a><a href='/claims'>My account</a><a href='/logout'>Sign out</a>"
        : "<a href='/login'>Sign in</a>";
    return $"<!doctype html><html lang='en'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>{WebUtility.HtmlEncode(title)} · College Portal</title><style>{css}</style></head><body><header class='top'><div class='brand'>College Portal</div><nav>{nav}</nav></header><main class='wrap'>{body}<p class='footer'>Demo application · Sign-in is managed by Keycloak.</p></main></body></html>";
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", (ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated == true) return Results.Redirect("/profile");
    var body = "<section class='hero'><span class='eyebrow'>Centralized sign-in demo</span><h1>One account. The right portal.</h1><p class='muted'>Sign in through Keycloak to open the dashboard for your college role. Access is checked by the application on every protected page.</p><a class='btn' href='/login'>Continue with Keycloak</a></section><section class='grid'><article class='card'><span class='tag'>Students</span><h2>Student portal</h2><p class='muted'>A role-protected student dashboard.</p></article><article class='card'><span class='tag'>Teachers</span><h2>Teacher portal</h2><p class='muted'>A role-protected teacher dashboard.</p></article><article class='card'><span class='tag'>Admins</span><h2>Admin portal</h2><p class='muted'>A role-protected admin dashboard.</p></article></section>";
    return Results.Content(Page("Welcome", body), "text/html");
});
app.MapGet("/login", () => Results.Challenge(new AuthenticationProperties { RedirectUri = "/profile" }, [OpenIdConnectDefaults.AuthenticationScheme]));
app.MapGet("/profile", (ClaimsPrincipal user) =>
{
    var groups = user.FindAll("groups").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
    if (groups.Contains("/Students")) return Results.Redirect("/student-dashboard");
    if (groups.Contains("/Teachers")) return Results.Redirect("/teacher-dashboard");
    if (groups.Contains("/Admins")) return Results.Redirect("/admin-dashboard");
    return Results.Redirect("/access-denied");
}).RequireAuthorization();

IResult Dashboard(string role, string description, ClaimsPrincipal user)
{
    var name = WebUtility.HtmlEncode(user.Identity?.Name ?? user.FindFirst("email")?.Value ?? "Signed-in user");
    var body = $"<section class='hero'><span class='eyebrow'>Your dashboard</span><h1>Welcome, {name}</h1><p><span class='tag'>{WebUtility.HtmlEncode(role)}</span></p><p class='muted'>{description}</p><a class='btn' href='/claims'>View account details</a></section>";
    return Results.Content(Page($"{role} dashboard", body, user), "text/html");
}
app.MapGet("/student-dashboard", (ClaimsPrincipal user) => Dashboard("Student", "You are signed in with the Students group.", user)).RequireAuthorization("StudentOnly");
app.MapGet("/teacher-dashboard", (ClaimsPrincipal user) => Dashboard("Teacher", "You are signed in with the Teachers group.", user)).RequireAuthorization("TeacherOnly");
app.MapGet("/admin-dashboard", (ClaimsPrincipal user) => Dashboard("Administrator", "You are signed in with the Admins group.", user)).RequireAuthorization("AdminOnly");
app.MapGet("/access-denied", (ClaimsPrincipal user) => Results.Content(Page("Access denied", "<section class='card'><span class='eyebrow'>Access denied</span><h1>This page is not available for your account.</h1><p class='muted'>Ask your Keycloak administrator to add the correct college group, then sign in again.</p><a class='btn' href='/profile'>Return to my dashboard</a></section>", user), "text/html")).AllowAnonymous();
app.MapGet("/claims", (ClaimsPrincipal user) =>
{
    var rows = string.Join("", user.Claims.OrderBy(c => c.Type).Select(c => $"<div class='detail'><strong>{WebUtility.HtmlEncode(c.Type)}</strong><br>{WebUtility.HtmlEncode(c.Value)}</div>"));
    var body = $"<section class='card'><span class='eyebrow'>Account</span><h1>Your sign-in details</h1><p class='muted'>These claims were received for this signed-in session.</p>{rows}</section>";
    return Results.Content(Page("Account details", body, user), "text/html");
}).RequireAuthorization();
app.MapGet("/logout", () => Results.SignOut(new AuthenticationProperties { RedirectUri = "/" }, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme])).RequireAuthorization();

app.Run();
