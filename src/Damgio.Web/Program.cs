using System.Reflection;
using Damgio.Infrastructure;
using Damgio.Infrastructure.Data;
using Damgio.Web.Auth;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Services;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/json", "application/javascript"]);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    // /api/... answers 401/403 JSON instead of redirecting to the login page.
    options.UseApiStatusCodesForApiPaths();
});

// W7: rolü değişen / kilitlenen kullanıcının çerez oturumu en geç 1 dakikada yeniden doğrulanır (varsayılan 30 dk).
builder.Services.Configure<Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

// D05: Cookie for MVC, JWT bearer for /api/v1 (signing key from user-secrets / env, D10).
builder.Services.AddDamgioApiAuthentication(builder.Configuration, builder.Environment, out var usesEphemeralJwtKey);

builder.Services.AddScoped<IDeskService, DeskService>();
builder.Services.AddSingleton<IQrCodeService, QrCodeService>();
builder.Services.Configure<PublicUrlOptions>(builder.Configuration.GetSection(PublicUrlOptions.SectionName));
builder.Services.AddScoped<IStampHistoryService, StampHistoryService>();

builder.Services
    .AddControllersWithViews()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Every [ApiController] validation failure returns the same ApiErrorResponse shape (VALIDATION + field details).
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(ApiErrorResponse.FromModelState(context.ModelState));
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Damgio API",
        Version = "v1",
        Description = "Damgio stamp-card Web API — used by the web portal and the iOS app.",
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Swagger "Authorize" button: paste the accessToken from POST /api/v1/auth/token.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Description = "POST /api/v1/auth/token ile alınan accessToken değerini girin (\"Bearer \" yazmadan).",
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var app = builder.Build();

if (usesEphemeralJwtKey)
{
    app.Logger.LogWarning(
        "Jwt:SigningKey ayarlanmamış; geliştirme için geçici bir anahtar üretildi. " +
        "Uygulama yeniden başlayınca eski token'lar geçersiz olur. Kalıcı anahtar için README'deki user-secrets adımına bakın.");
}

try
{
    // Uygulama başlarken Seeder'ı tetikle
    await DbSeeder.SeedAsync(app.Services);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Veritabanı tohumlama (DbSeeder) atlandı: {Message}", ex.Message);
}

// W8: Turkish error pages for MVC, ApiErrorResponse JSON for every /api error (exceptions and unknown routes too).
app.UseDamgioErrorHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Damgio API v1"));
}

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Exposed for WebApplicationFactory integration tests.
public partial class Program;
