using CoreX.BankClient;
using CoreX.Networking.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
string serverUrl = Environment.GetEnvironmentVariable("BANK_SERVER_URL") ?? "http://127.0.0.1:5090";
if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var serverAddress) ||
    (serverAddress.Scheme != Uri.UriSchemeHttp && serverAddress.Scheme != Uri.UriSchemeHttps))
    throw new InvalidOperationException("BANK_SERVER_URL must be an absolute HTTP or HTTPS URL.");

builder.Services.AddNetworkingHttpClient(options =>
{
    options.BaseAddress = serverAddress;
    options.AllowAutoRedirect = false;
});
builder.Services.AddTransient<BankApiClient>();
builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.IdleTimeout = TimeSpan.FromMinutes(20);
});

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseRouting();
app.UseSession();
app.MapRazorPages();
app.Urls.Add(Environment.GetEnvironmentVariable("BANK_CLIENT_WEB_URL") ?? "http://127.0.0.1:5091");
await app.RunAsync();
