using Microsoft.AspNetCore.Mvc;

namespace GeekShelf_Web.Controllers;

// Forwards collection requests to the API, so the browser needs no CORS setup
[Route("api/collection/{id?}")]
public class CollectionProxyController(IHttpClientFactory factory) : Controller
{
    [HttpGet("/api/search")]
    public async Task<IActionResult> Search()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/search" + Request.QueryString);
        request.Headers.TryAddWithoutValidation("Authorization", Request.Headers.Authorization.ToString());
        using var response = await factory.CreateClient("GeekShelfApi").SendAsync(request);
        return new ContentResult { StatusCode = (int)response.StatusCode, ContentType = "application/json",
            Content = await response.Content.ReadAsStringAsync() };
    }

    [AcceptVerbs("POST", "DELETE", Route = "/api/import/{platform}")]
    public Task<IActionResult> Import(string platform) => ForwardImport($"api/import/{Uri.EscapeDataString(platform)}");

    private async Task<IActionResult> ForwardImport(string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(Request.Method), url);
        if (Request.Method == "POST")
        {
            request.Content = new StreamContent(Request.Body);
            request.Content.Headers.TryAddWithoutValidation("Content-Type", Request.ContentType);
        }
        request.Headers.TryAddWithoutValidation("Authorization", Request.Headers.Authorization.ToString());
        using var response = await factory.CreateClient("GeekShelfApi").SendAsync(request);
        return new ContentResult { StatusCode = (int)response.StatusCode, ContentType = "application/json",
            Content = await response.Content.ReadAsStringAsync() };
    }

    [AcceptVerbs("GET", "POST", "PUT", "DELETE")]
    public async Task<IActionResult> Forward(string? id)
    {
        var url = id is null ? "api/collection" : $"api/collection/{Uri.EscapeDataString(id)}";
        using var request = new HttpRequestMessage(new HttpMethod(Request.Method), url);
        request.Headers.TryAddWithoutValidation("Authorization", Request.Headers.Authorization.ToString());
        if (Request.Method is "POST" or "PUT")
        {
            request.Content = new StreamContent(Request.Body);
            request.Content.Headers.TryAddWithoutValidation("Content-Type", Request.ContentType);
        }
        try
        {
            using var response = await factory.CreateClient("GeekShelfApi").SendAsync(request, HttpContext.RequestAborted);
            Response.StatusCode = (int)response.StatusCode;
            Response.ContentType = response.Content.Headers.ContentType?.ToString();
            if (response.StatusCode != System.Net.HttpStatusCode.NoContent)
                await response.Content.CopyToAsync(Response.Body);
            return new EmptyResult();
        }
        catch (HttpRequestException) { return StatusCode(502); }
    }
}
