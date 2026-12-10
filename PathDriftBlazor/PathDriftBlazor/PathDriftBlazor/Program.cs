using PathDriftBlazor.Components;
using PathDriftBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddGrpc();
// Singleton: shared by every gRPC call and every browser tab, and outlives both.
builder.Services.AddSingleton<IPathStore, InMemoryPathStore>();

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
app.MapGrpcService<PingService>();
app.MapGrpcService<PathIngestService>();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
