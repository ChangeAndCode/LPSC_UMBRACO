// Program.cs
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add CORS before Umbraco setup
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJS",
        builder =>
        {
            builder.WithOrigins("http://localhost:3000") // Your Next.js development URL
                   .AllowAnyMethod()
                   .AllowAnyHeader()
                   .AllowCredentials();
        });
});

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()  // Enable Delivery API for headless
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

// Add CORS middleware before Umbraco middleware
app.UseCors("AllowNextJS");

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseInstallerEndpoints();
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();