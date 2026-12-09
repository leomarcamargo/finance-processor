using Microsoft.EntityFrameworkCore;
using FinanceProcessor.API.Endpoints;
using FinanceProcessor.API.Middlewares;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.ServiceDefaults;

namespace FinanceProcessor.API.Extensions;

public static class AppExtensions
{
    public static WebApplication UseArchitectures(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseMiddleware<CorrelationIdMiddleware>();

        // The API description is a development tool; it is not published in other environments.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "FinanceProcessor API v1");
                options.RoutePrefix = "swagger";
            });
        }

        app.MapEndpoints();
        app.MapDefaultEndpoints();

        // Applied on startup only so that whoever clones the project can run it with one command. In a real
        // environment the migrations are applied as a separate, controlled step.
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        db.Database.Migrate();

        return app;
    }

}