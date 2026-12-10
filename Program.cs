// Configures Razor Pages, session state, the MDMS API HttpClient, and session authorization middleware.
var builder = WebApplication.CreateBuilder(args);

// Store session state in memory with an HttpOnly cookie that persists across an 8-hour idle window.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".MDMS.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(8);
});
builder.Services.AddHttpContextAccessor();

// Register a typed API transport and feature clients. The bearer handler reads the session JWT per request.
builder.Services.AddTransient<MDMS_Project_RazorPages.Services.SessionBearerTokenHandler>();
builder.Services.AddHttpClient<MDMS_Project_RazorPages.Services.MdmsApi>(client =>
{
    var baseUrl = builder.Configuration["ApiSettings:BaseUrl"]
        ?? builder.Configuration["Api:BaseUrl"]
        ?? "http://localhost:5181";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<MDMS_Project_RazorPages.Services.SessionBearerTokenHandler>();
builder.Services.AddScoped<MDMS_Project_RazorPages.Services.MeterCommandApiClient>();
builder.Services.AddScoped<MDMS_Project_RazorPages.Services.BillingApiClient>();
builder.Services.AddScoped<MDMS_Project_RazorPages.Services.PaymentApiClient>();
builder.Services.AddScoped<MDMS_Project_RazorPages.Services.AlertApiClient>();

// Enforce session and role checks globally across all Razor Pages via RequireSessionFilter.
builder.Services.AddRazorPages()
    .AddMvcOptions(options =>
    {
        options.Filters.Add(new MDMS_Project_RazorPages.Security.RequireSessionFilter());
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

// Re-execute status code errors (e.g., 404) through the NotFound Razor Page.
app.UseStatusCodePagesWithReExecute("/NotFound", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
// Session must be enabled before authorization and Razor Page execution so filters can read session tokens.
app.UseSession();
app.UseAuthorization();
app.MapRazorPages();

app.Run();
