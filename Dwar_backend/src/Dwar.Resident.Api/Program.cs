using System.Text;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Common.Middleware;
using Dwar.Resident.Api.Infrastructure.DependencyInjection;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
if (builder.Environment.IsDevelopment())
    builder.Services.AddCors(o =>
        o.AddPolicy("FrontendDevelopment", p =>
            p.WithOrigins("http://localhost:5173")
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Authorization", "Content-Type", "Accept")
                .AllowCredentials()
        )
    );
builder.Services.Configure<ApiBehaviorOptions>(o =>
    o.InvalidModelStateResponseFactory = c => new BadRequestObjectResult(
        ApiResponse<object>.Fail("Validation failed.", c.ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToList())
    )
);
builder.Services.AddDbContext<ResidentDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("Connection string missing."))
);
builder.Services.AddResidentModules(builder.Configuration);
var issuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT issuer missing.");
var audience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT audience missing.");
var key = builder.Configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("JWT key missing.");
builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ClockSkew = TimeSpan.Zero,
        };
        o.Events = new()
        {
            OnChallenge = async c =>
            {
                c.HandleResponse();
                c.Response.StatusCode = 401;
                await c.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Authentication is required."));
            },
            OnForbidden = async c =>
            {
                c.Response.StatusCode = 403;
                await c.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Access is forbidden."));
            },
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition(
        "Bearer",
        new()
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
        }
    );
});
var app = builder.Build();
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("FrontendDevelopment");
}
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
