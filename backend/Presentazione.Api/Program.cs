using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Presentazione.Api.Data;
using System.Text;
using Presentazione.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Configurazione del Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=presentationhub.db;Cache=Shared;",
        sqliteOptions => sqliteOptions.CommandTimeout(30)
    ));

// 2. Configurazione JWT Authentication
// Il segreto NON ha più un valore di fallback nel codice: deve arrivare da
// user-secrets / variabili d'ambiente (Jwt__Secret) / Key Vault in produzione.
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException(
        "Jwt:Secret non configurato. Impostalo con user-secrets o la variabile d'ambiente Jwt__Secret.");

if (jwtSecret.Length < 32)
{
    throw new InvalidOperationException("Jwt:Secret deve essere lungo almeno 32 caratteri.");
}

var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "PresentazioneApi",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "PresentazioneFrontend",
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddHttpClient<IDevModeAiService, DevModeAiService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(3); // Timeout ragionevole per le chiamate AI
});
builder.Services.AddOpenApi();

// 3. CORS con credenziali (necessario per far passare il token dal frontend)
// Le origini sono lette da configurazione, così in produzione si possono cambiare senza ricompilare.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[]
    {
        "http://localhost:5173",
        "http://localhost:4173",
        "https://presentazionetp.vercel.app"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .WithHeaders("Content-Type", "Authorization")
            .WithMethods("GET", "POST", "PUT", "OPTIONS")
            .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");

// 4. Middleware di sicurezza (DEVONO stare prima di MapControllers)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 5. SEEDING ADMIN
// Il primo admin viene creato SOLO se esiste la chiave Admin:InitialPassword
// (user-secrets / Admin__InitialPassword). Nessuna password è scritta nel codice.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();

    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var initialPassword = builder.Configuration["Admin:InitialPassword"];

    if (!context.AdminUsers.Any(u => u.Username == "admin"))
    {
        if (string.IsNullOrWhiteSpace(initialPassword))
        {
            logger.LogWarning("Nessun admin presente e Admin:InitialPassword non configurata: admin non creato.");
        }
        else
        {
            context.AdminUsers.Add(new Presentazione.Api.Models.AdminUser
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(initialPassword, 11),
                CreatedAt = DateTime.UtcNow
            });
            context.SaveChanges();
            logger.LogInformation("Admin iniziale creato.");
        }
    }
}

app.Run();
