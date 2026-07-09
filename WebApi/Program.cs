using DATA.Interfaces;
using DATA.Models;
using DATA.Repositories;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using WebApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Serilog: write logs to the console and to a daily rolling file.
var logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(logger);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core DbContext (connection string in appsettings.json).
builder.Services.AddDbContext<EventSystemContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Repositories (data-access layer).
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Services (business-logic layer).
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IStatsService, StatsService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();

// External API call + cache support for the weather service.
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();

// CORS: the Client project runs on a different origin.
builder.Services.AddCors(p => p.AddPolicy("corsapp", policy =>
    policy.WithOrigins("*").AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("corsapp");

app.UseAuthorization();

app.MapControllers();

app.Run();
