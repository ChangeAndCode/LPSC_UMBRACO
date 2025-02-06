// Program.cs
using LPSC.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Get CORS configuration from appsettings.json
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var corsPolicyName = builder.Configuration.GetValue<string>("Cors:PolicyName") ?? "DefaultPolicy";

// Add CORS before Umbraco setup
builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicyName,
        builder =>
        {
            builder.WithOrigins(corsOrigins)
                   .AllowAnyMethod()
                   .AllowAnyHeader()
                   .AllowCredentials();
        });
});

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<IEmailTemplateFactory, EmailTemplateFactory>();
builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddDeliveryApi()  // Enable Delivery API for headless
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

// Add CORS middleware before Umbraco middleware
app.UseCors(corsPolicyName);

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
    })
    .WithEndpoints(u =>
    {
        u.UseInstallerEndpoints();
        u.UseBackOfficeEndpoints();
    });

await app.RunAsync();