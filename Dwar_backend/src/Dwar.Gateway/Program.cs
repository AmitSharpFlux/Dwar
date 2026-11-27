var builder = WebApplication.CreateBuilder(args);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
        options.AddPolicy("FrontendDevelopment", policy =>
            policy
                .WithOrigins("http://localhost:5173")
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Authorization", "Content-Type", "Accept")
                .AllowCredentials()
        )
    );
}
var app = builder.Build();
if (app.Environment.IsDevelopment())
    app.UseCors("FrontendDevelopment");
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapReverseProxy();
app.Run();
