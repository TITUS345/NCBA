using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NCBA.API.Data;

var builder = WebApplication.CreateBuilder(args);

// Load the secure local environment variables from your .env file
Env.Load();

// Read your database string from the .env parameters
string connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRING") ?? "";

// Register your Database Context Layer into Kestrel's runtime pipeline
builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHttpClient();
builder.Services.AddHostedService<NCBA.API.Services.PostingService>();

// Configure the app framework to accept and route standard XML/SOAP payloads
builder.Services.AddControllers()
                .AddXmlSerializerFormatters(); // Crucial for handling NCBA XML structures

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment())
// {
//     app.UseSwagger();
//     app.UseSwaggerUI();
// }
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection(); // Enforces the HTTPS requirement mandated by NCBA

// Map the API routes directly to your GatewayController
app.MapControllers();

app.Run();
