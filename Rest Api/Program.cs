using Microsoft.EntityFrameworkCore;
using Rest_Api.Model;
using Rest_Api.Repo;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IParkingRepository, ParkingRepository>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(Secret.ConnectionString));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
