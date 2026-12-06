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

// Register the named "mdms" HttpClient targeting the backend REST API.
builder.Services.AddHttpClient("mdms", client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5178";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddScoped<MDMS_Project_RazorPages.Services.MdmsApi>();

// Enforce session and role checks globally across all Razor Pages via RequireSessionFilter.
builder.Services.AddRazorPages()
    .AddMvcOptions(options => options.Filters.Add(new MDMS_Project_RazorPages.Security.RequireSessionFilter()));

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
