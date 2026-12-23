using GeekShelf_API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
var projectId = "geekshelfonline";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    // Firebase publishes its signing keys here; no service account key is needed
    options.Authority = $"https://securetoken.google.com/{projectId}";
    options.Audience = projectId;
    options.MapInboundClaims = false;
});
builder.Services.AddHttpClient<FirestoreCollection>(client => client.BaseAddress =
    new Uri($"https://firestore.googleapis.com/v1/projects/{projectId}/databases/(default)/"));
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<GameImport>();
var app = builder.Build();
if (app.Configuration.GetValue<bool>("UseHttpsRedirection")) app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.MapControllers();
app.Run();
