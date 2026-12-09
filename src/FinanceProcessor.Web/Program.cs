using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Web.ApiClients;
using FinanceProcessor.Web.Components;
using FinanceProcessor.Web.Handlers;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The address is resolved by Aspire service discovery; resilience comes from the service defaults.
builder.Services.AddTransient<CorrelationIdHandler>();
builder.Services.AddHttpClient<ApiClient>(client => client.BaseAddress = new Uri("https+http://api"))
    .AddHttpMessageHandler<CorrelationIdHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();
