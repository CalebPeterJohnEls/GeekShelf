using GeekShelf_Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient("GeekShelfApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException("ApiBaseUrl is missing."));
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<ApiService>();
var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
if (app.Configuration.GetValue<bool>("UseHttpsRedirection")) app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute("default", "{controller=Account}/{action=Login}/{id?}").WithStaticAssets();
app.Run();
