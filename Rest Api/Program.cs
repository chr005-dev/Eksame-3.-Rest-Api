using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Rest_Api.Authentication;
using Rest_Api.Model;
using Rest_Api.Repo;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var useInMemoryRepository = builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("Parking:UseInMemoryRepository");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!useInMemoryRepository && string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection before starting the API.");
}

var jwtSettings = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSettings["Key"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = !string.IsNullOrWhiteSpace(jwtKey)
            ? new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtKey))
            : null
    };
})
.AddScheme<AuthenticationSchemeOptions, RaspberryPiApiKeyHandler>(RaspberryPiApiKeyHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

// Add services to the container.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAny", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});


builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

if (useInMemoryRepository)
{
    builder.Services.AddSingleton<IParkingRepository, ParkingRepository>();
}
else
{
    builder.Services.AddScoped<IParkingRepository, ParkingRepositoryDB>();
    builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowAny");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
