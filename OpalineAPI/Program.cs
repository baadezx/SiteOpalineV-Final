using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OpalineAPI.Data;
using OpalineAPI.Models;
using OpalineAPI.Repositories;
using OpalineAPI.Services;
using System.Text.Json.Serialization;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuração ----------
// A chave JWT NUNCA fica no código nem no repositório. Em desenvolvimento:
//   dotnet user-secrets set "Jwt:Key" "<mínimo 32 caracteres>"
// Em produção: variável de ambiente Jwt__Key (ou Key Vault / secret manager).
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.Configure<FreteOptions>(builder.Configuration.GetSection(FreteOptions.Section));

var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException(
        "Jwt:Key ausente ou curta demais (mínimo 32 caracteres). Configure com: dotnet user-secrets set \"Jwt:Key\" \"<chave-secreta>\"");

// ---------- Banco ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Identity (apenas gerenciamento de usuários/senhas/papéis; sem cookies de sessão) ----------
builder.Services.AddIdentityCore<Usuario>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.AllowedForNewUsers = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

// ---------- JWT Bearer ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // mantém "sub", "email", "role" como no token
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

// ---------- CORS ----------
// O Client MVC chama a API pelo servidor (BFF), então CORS não é necessário.
// Só é habilitado se "Cors:AllowedOrigins" for preenchido (ex.: um front em outra origem).
var origens = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (origens.Length > 0)
{
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));
}

// ---------- MVC / JSON ----------
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// ---------- DI ----------
builder.Services.AddScoped<CategoriaRepository>();
builder.Services.AddScoped<ProdutoRepository>();
builder.Services.AddScoped<CategoriaService>();
builder.Services.AddScoped<ProdutoService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<FreteService>();
builder.Services.AddScoped<PedidoService>();

// ---------- Swagger com suporte a Bearer ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Informe apenas o access token JWT."
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = new List<string>()
    });
});

var app = builder.Build();

// ---------- Papéis e administrador inicial (opcional, vindo de configuração) ----------
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in new[] { "Admin", "Cliente" })
            if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole(r));

        await scope.ServiceProvider.GetRequiredService<FreteService>().SemearAsync();

        var email = app.Configuration["Admin:Email"];
        var senha = app.Configuration["Admin:Senha"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(senha))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            if (await users.FindByEmailAsync(email) == null)
            {
                var admin = new Usuario { UserName = email, Email = email, Nome = app.Configuration["Admin:Nome"] ?? "Administrador", DataCriacao = DateTime.UtcNow };
                var res = await users.CreateAsync(admin, senha);
                if (res.Succeeded) await users.AddToRoleAsync(admin, "Admin");
                else logger.LogWarning("Admin inicial não criado: {Erros}", string.Join("; ", res.Errors.Select(e => e.Description)));
            }
        }
    }
    catch (Exception ex)
    {
        // Ex.: migrations ainda não aplicadas. A API sobe, mas o log avisa.
        logger.LogWarning(ex, "Não foi possível semear papéis/admin. Aplique as migrations (dotnet ef database update) e reinicie.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
// Imagens enviadas pelo painel: {ContentRoot}/uploads -> /uploads
var pastaUploads = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(Path.Combine(pastaUploads, "produtos"));
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(pastaUploads), RequestPath = "/uploads" });
if (origens.Length > 0) app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
public partial class Program { }
