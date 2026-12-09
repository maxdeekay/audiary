using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Exceptions;
using Data;
using Auth;
using Users;
using Music;
using Collections;
using Feed;

// "backfill-deezer [--apply|--reset]" runs the one-off Deezer backfill instead of the web server.
var isBackfill = args.FirstOrDefault() == DeezerBackfill.Command;
var builder = WebApplication.CreateBuilder(isBackfill ? [] : args);

if (isBackfill)
    builder.Configuration["Logging:LogLevel:Default"] = "Warning";

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ICollectionService, CollectionService>();
builder.Services.AddScoped<IFeedService, FeedService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.Configure<MusicOptions>(builder.Configuration.GetSection(MusicOptions.Section));
builder.Services.AddHostedService<DeezerBackfillService>();
builder.Services.AddHttpClient<IDeezerService, DeezerService>(client =>
{
    client.BaseAddress = new Uri("https://api.deezer.com/");
    client.Timeout = TimeSpan.FromSeconds(15);
    // Genre names are localised by the caller's region unless a language is requested.
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
});
builder.Services.AddTransient<ThrottlingHandler>();
builder.Services.AddHttpClient<IMusicBrainzService, MusicBrainzService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Audiary/1.0 (max.assermark@gmail.com)");
}).AddHttpMessageHandler<ThrottlingHandler>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(
            "http://localhost:5173",
            "https://audiary.net"
        )
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (isBackfill)
{
    await DeezerBackfill.Run(app.Services, args[1..]);
    return;
}

app.UseMiddleware<ApiExceptionHandlerMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
