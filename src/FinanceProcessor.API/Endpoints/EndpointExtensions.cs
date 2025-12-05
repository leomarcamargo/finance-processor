namespace FinanceProcessor.API.Endpoints;

public static class EndpointExtensions
{
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        app.MapDashboardEndpoints();
        app.MapFileUploadEndpoints();
        app.MapTransactionEndpoints();
            
        return app;
    }
}