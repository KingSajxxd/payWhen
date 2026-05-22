using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using payWhen.API.Data;
using payWhen.API.Services;


var builder = WebApplication.CreateBuilder(args);

// -------------------------------------------------------
// SERVICES
// Register everything the app needs here.
// ASP.NET Core will inject these wherever you ask for them.
// -------------------------------------------------------

// EF Core — tells it to use PostgreSQL with the connection string from appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT auth setup
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key missing from config");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,           // reject expired tokens
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<TokenService>();
// Scoped = one instance per HTTP request — right for most services
builder.Services.AddControllers();

// CORS — allows the Blazor web app (different port) to call this API
// Without this the browser blocks cross-origin requests
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWeb", policy =>
        policy.WithOrigins(
                "http://localhost:5192",
                "https://localhost:5192",
                "http://localhost:7001",   // in case port varies
                "http://localhost:7001")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Tell Swagger this API uses Bearer token auth
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT token here"
    });

    // Apply it to all endpoints
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


var app = builder.Build();

// -------------------------------------------------------
// MIDDLEWARE PIPELINE
// Every request passes through these in order, top to bottom
// -------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();  // visit /swagger to browse and test your API
}

app.UseHttpsRedirection();
app.UseCors("AllowWeb");    // must come before auth middleware
app.UseAuthentication();    // "who are you?" — reads the JWT token
app.UseAuthorization();     // "are you allowed?" — checks permissions
app.MapControllers();

app.Run();