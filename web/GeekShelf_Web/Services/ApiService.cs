namespace GeekShelf_Web.Services;
public class ApiService(IHttpClientFactory factory, ILogger<ApiService> logger)
{
    private readonly HttpClient _httpClient = factory.CreateClient("GeekShelfApi");
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync("api/health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex) { logger.LogWarning(ex, "API unavailable"); return false; }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
    }
}
