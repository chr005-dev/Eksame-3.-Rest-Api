using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rest_Api.Authentication;
using Rest_Api.Model;
using Rest_Api.Repo;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection before starting the API.");
}

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

// Add services to the container.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin();
        }

        policy.AllowAnyMethod().AllowAnyHeader();
    });
});


builder.Services.AddControllers();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, RaspberryPiApiKeyHandler>(RaspberryPiApiKeyHandler.SchemeName, _ => { });
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<IParkingRepository, ParkingRepositoryDB>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    var sqlLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SmartParking.Sql");
    app.UseExceptionHandler(new ExceptionHandlerOptions
    {
        SuppressDiagnosticsCallback = context =>
        {
            for (Exception? error = context.Exception; error is not null; error = error.InnerException)
            {
                if (error is SqlException sqlError)
                {
                    // Log only numeric codes. SqlException messages can contain server and query details.
                    var numbers = string.Join(", ", sqlError.Errors.Cast<SqlError>().Select(e => e.Number).Distinct());
                    var traceId = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
                    sqlLogger.LogError("SQL-fejl. Fejlnumre: {SqlErrorNumbers}. Sporings-id: {TraceId}.",
                        numbers, traceId);
                    return true;
                }
            }

            return false;
        }
    });
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
