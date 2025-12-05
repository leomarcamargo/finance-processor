using Microsoft.EntityFrameworkCore;
using FinanceProcessor.API.Endpoints;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.ServiceDefaults;

namespace FinanceProcessor.API.Extensions;

public static class AppExtensions
{
    public static WebApplication UseArchitectures(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "FinanceProcessor API v1");
            options.RoutePrefix = "swagger";
        });

        app.MapEndpoints();

        // Configure the HTTP request pipeline.
        app.UseExceptionHandler();

        // Map endpoints
        app.MapDefaultEndpoints();

        // Auto apply migration
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        db.Database.Migrate();

        return app;
    }

}