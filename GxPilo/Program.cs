using System.Net.Http.Headers;
using BlazorDownloadFile;
using Blazored.LocalStorage;
using GxDicto.Services;

using GxPilo;
using GxPilo.Components.GxTools;
//using GxPilo.Dicos;
using GxPilo.Services;
using GxPilo.Services.Adspec;

using GxOdShared.GxGuards;
using GxShared.Helpers;
using GxOdShared.GxMapping;
using GxShared.Cols;
using GxShared.Sess;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using Simple.OData.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// ----------------------------
// Configuration
// ----------------------------
builder.Services.AddSingleton(builder.Configuration);
var backUrlBrut = builder.Configuration["BackendUrl"] ?? throw new InvalidOperationException("BackendUrl missing");
var backendUrl = backUrlBrut.TrimEnd('/') + "/";

// ----------------------------
// Core Services
// ----------------------------
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddBlazorBootstrap();
builder.Services.AddBlazorDownloadFile();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// ----------------------------
// Auth & Security
// ----------------------------
// OR if you want to use the interface everywhere:
builder.Services.AddScoped<ILocalizationService, LocalizationService>();
builder.Services.AddTransient<AuthDelegatingHandler>();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<MyAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<MyAuthStateProvider>());
// 1. Consolidated HttpClient Registrations (3)
// --------------------------------------------
builder.Services.AddHttpClient("AuthClient", client =>
    client.BaseAddress = new Uri($"{backendUrl}api/"))
    .AddHttpMessageHandler<AuthDelegatingHandler>();
builder.Services.AddHttpClient("ODataClient", client =>
{
    client.BaseAddress = new Uri($"{backendUrl}odata/");
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddHttpMessageHandler<AuthDelegatingHandler>();
//builder.Services.AddHttpClient("ODataDcClient", client =>
//{
//    client.BaseAddress = new Uri($"{backendUrl}odata2/");
//    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
//})
//.AddHttpMessageHandler<AuthDelegatingHandler>();
builder.Services.AddHttpClient("LocalClient", client =>
{
    client.BaseAddress = new Uri($"{backendUrl}api/");
    client.DefaultRequestHeaders.Add("X-Requested-With", "Fetch");
});
builder.Services.AddScoped<ILocalizationService, LocalizationService>();
//builder.Services.AddScoped<LocalizationService>(sp =>
//{
//    var http = sp.GetRequiredService<IHttpClientFactory>()
//           .CreateClient("AuthClient");

//    var logger = sp.GetRequiredService<ILogger<LocalizationService>>();
//    return new LocalizationService(http, logger);
//});
// ------------------------------------------------
// 2. Register Custom OData Client Factory
// ------------------------------------------------
// Register your custom implementation of the factory
builder.Services.AddScoped<IODataClientFactory>(sp =>
    new SimpleODataClientFactory(sp.GetRequiredService<IHttpClientFactory>()));
// Optional: If you want to inject ODataClient directly in some services,
// you can still register it as a scoped service using your factory
builder.Services.AddScoped<IODataClient>(sp =>
    sp.GetRequiredService<IODataClientFactory>().CreateClient());
// ----------------------------
// Guard Services (Dependency Fix)
// ----------------------------
builder.Services.AddScoped<IPendingOpsStore, NoOpOpsStore>(); // Required for PendingChangesGuard
builder.Services.AddScoped<IPendingChangesGuard, PendingChangesGuard>();

// Column preferences client wrapper
builder.Services.AddScoped<ColumnPreferencesClient>();
// ----------------------------
// App Services
// ----------------------------
builder.Services.AddAutoMapper(
    cfg => { },
    typeof(SharedMappingProfile).Assembly);

// ----------------------------
// Core State & Context Services
// ----------------------------
builder.Services.AddScoped<Userbag>();
builder.Services.AddScoped<ChildVars>();
builder.Services.AddScoped<RendGxAgres>();
builder.Services.AddScoped<ClieAppState>();
builder.Services.AddScoped<SessionContextService>();
builder.Services.AddScoped<SessionContextClient>();
builder.Services.AddScoped<ISystemAdminClient, SystemAdminClient>();

// ----------------------------
// Authentication & Sync Services
// ----------------------------
//builder.Services.AddScoped<MyAuthStateProvider>();
//builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<MyAuthStateProvider>());
builder.Services.AddScoped<IPuzzleSyncService, PuzzleSyncService>();

// ----------------------------
// HttpClient Services
// ----------------------------
builder.Services.AddScoped<HttpClientService>();          // auto-refresh before requests
builder.Services.AddScoped<TokenAwareClientManager>();    // raw client with token attached
builder.Services.AddScoped<AppVersionService>();

//builder.Services.AddScoped<Userbag>();
//builder.Services.AddScoped<IPuzzleSyncService, PuzzleSyncService>();
//builder.Services.AddScoped<ChildVars>();
//builder.Services.AddScoped<RendAgres>();
//builder.Services.AddScoped<ClieAppState>();
//builder.Services.AddScoped<SessionContextService>();
//builder.Services.AddScoped<SessionContextClient>();
//builder.Services.AddScoped<HttpClientService>();
//builder.Services.AddScoped<TokenAwareClientManager>();

builder.Services.AddScoped<TblJsonRender>();
builder.Services.AddScoped<LinkSerialiser>();
builder.Services.AddScoped<IGadocLoader, DocHostService>();
builder.Services.AddScoped<DocHost>();

builder.Services.AddSingleton<IMessageService, MessageService>();
//builder.Services.AddSingleton<PouchDbService>();

// ----------------------------
// Startup
// ----------------------------
var host = builder.Build();
// Optionally load default language at startup
//var loc = host.Services.GetRequiredService<LocalizationService>();
//await loc.SetLanguageAsync("en");
var localStorage = host.Services.GetRequiredService<ILocalStorageService>();
var authProvider = host.Services.GetRequiredService<MyAuthStateProvider>();

if (await localStorage.GetItemAsync<bool>("force-reset"))
{
    await localStorage.ClearAsync();
    await authProvider.NotifyUserLogout();
}

await host.RunAsync();
public class ApiSettings
{
    public string BackendUrl { get; set; } = string.Empty;
    public string ApiUrl { get; set; } = string.Empty;
    public string FrontendUrl { get; set; } = string.Empty;
    public string BackendUrl22 { get; set; } = string.Empty;
    public string ApiUrl22 { get; set; } = string.Empty;
    public string FrontendUrl22 { get; set; } = string.Empty;
}
