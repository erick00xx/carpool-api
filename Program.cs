using Microsoft.EntityFrameworkCore;
using CarpoolApi.Data;
using CarpoolApi.Hubs;
using CarpoolApi.Services;
using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSignalR();
builder.Services.AddSwaggerGen(c =>
{
    c.EnableAnnotations(); // Habilitar documentacion de swagger xd

    // Configure Swagger to use JWT authorization
    var securityScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Ingresa el token JWT en este formato: Bearer {tu_token_aqui}",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new Microsoft.OpenApi.Models.OpenApiReference
        {
            Id = "Bearer",
            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme
        }
    };
    c.AddSecurityDefinition(securityScheme.Reference.Id, securityScheme);
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

// Configure PostgreSQL connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Dependency Injection
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUniversityService, UniversityService>();
builder.Services.AddScoped<IStopPointService, StopPointService>();
builder.Services.AddScoped<IRideService, RideService>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IRideSearchService, RideSearchService>();
builder.Services.AddScoped<IRouteFareService, RouteFareService>();
builder.Services.AddScoped<IAgreementService, AgreementService>();
builder.Services.AddScoped<IAdminDriverService, AdminDriverService>();
builder.Services.AddScoped<ICampusTripService, CampusTripService>();
builder.Services.AddScoped<IUniversityBusService, UniversityBusService>();
builder.Services.AddScoped<INewsService, NewsService>();
builder.Services.AddHttpClient<IJsonPeService, JsonPeService>();

//Add CORS policy
// NOTA: SignalR con WebSockets require que el origen sea explícito si usas AllowCredentials.
// Para desarrollo local es cómodo permitir todo, en producción especifica los orígenes del frontend.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true) // Permite cualquier origen (equivalente a AllowAnyOrigin pero compatible con AllowCredentials)
            .AllowAnyMethod()
            .AllowAnyHeader();
            // .AllowCredentials(); // Requerido por SignalR
    });
});

// Configure JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    // SignalR no puede enviar el header Authorization en WebSockets desde el navegador,
    // por lo que lee el token desde el query string: ?access_token=...
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

var app = builder.Build();


// --- INICIO: AUTO-MIGRACIÓN DE BASE DE DATOS ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        
        Console.WriteLine("Verificando migraciones pendientes...");
        if (context.Database.GetPendingMigrations().Any())
        {
            Console.WriteLine("Aplicando migraciones pendientes a la base de datos...");
            context.Database.Migrate();
            Console.WriteLine("Migraciones aplicadas correctamente.");
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocurrió un error fatal al intentar migrar la base de datos durante el arranque.");
        throw;
    }
}
// --- FIN: AUTO-MIGRACIÓN ---


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Enable CORS
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

var configuredUploadsPath = builder.Configuration["Storage:UploadsPath"];
var uploadsDirectory = !string.IsNullOrWhiteSpace(configuredUploadsPath)
    ? (Path.IsPathRooted(configuredUploadsPath) ? configuredUploadsPath : Path.Combine(builder.Environment.ContentRootPath, configuredUploadsPath))
    : Path.Combine(builder.Environment.ContentRootPath, "uploads");

if (!Directory.Exists(uploadsDirectory))
{
    Directory.CreateDirectory(uploadsDirectory);
}

app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsDirectory),
    RequestPath = "/uploads"
});

app.MapControllers();
app.MapHub<RideHub>("/hubs/ride");
app.MapHub<CampusTripHub>("/hubs/campustrip");
app.MapHub<UniversityBusHub>("/hubs/bus");

app.Run();
