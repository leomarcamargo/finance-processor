namespace FinanceProcessor.API.Endpoints;

public static class EndpointExtensions
{
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        app.MapDashboardEndpoints();
        app.MapFileEndpoints();
        app.MapTransactionEndpoints();
            
        return app;
    }
}