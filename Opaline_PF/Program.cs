using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using Opaline_PF.Services;

var builder = WebApplication.CreateBuilder(args);

var secureCookie = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

// ---------- Autenticação (BFF) ----------
// A autenticação real é o JWT emitido pela OpalineAPI. Este cookie NÃO é uma sessão do Identity: é apenas
// o contêiner criptografado (Data Protection), HttpOnly/Secure/SameSite, onde o servidor do client guarda
// o access token e o refresh token. O browser nunca recebe o JWT (nada em localStorage/JS).
builder.Services
    .AddAuthentication(AuthConstants.Scheme)
    .AddCookie(AuthConstants.Scheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AcessoNegado";
        options.Cookie.Name = "opaline.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = secureCookie;
        options.SlidingExpiration = false; // a duração real é a do refresh token
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = TokenRefresher.ValidateAsync
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "opaline.csrf";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = secureCookie;
});

// ---------- API ----------
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("ApiSettings"));

void ConfigureClient(IServiceProvider sp, HttpClient client)
{
    var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(15);
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddHttpClient<OpalineApiClient>(ConfigureClient).AddHttpMessageHandler<BearerTokenHandler>();
builder.Services.AddHttpClient<AuthApiClient>(ConfigureClient); // sem Bearer: login/registro/refresh/logout

builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CarrinhoBuilder>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

var ptBr = new CultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(ptBr),
    SupportedCultures = new List<CultureInfo> { ptBr },
    SupportedUICultures = new List<CultureInfo> { ptBr }
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();

public partial class Program { }
