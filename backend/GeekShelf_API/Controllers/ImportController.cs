using GeekShelf_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeekShelf_API.Controllers;

[ApiController, Authorize, Route("api/import")]
public class ImportController(GameImport import, FirestoreCollection store) : ControllerBase
{
    public record ImportRequest(string Account);

    private static string StatusFor(ImportedGame g) =>
        g.Progress == 100 ? "Completed" : g.Progress > 0 || g.Minutes > 0 ? "In progress" : "Planned";

    // Never replaces a status the user chose, or a cover that already works
    private static ImportedGame Merge(ImportedGame g, System.Text.Json.Nodes.JsonObject old)
    {
        var cover = old["imageUrl"]?.ToString() ?? "";
        var broken = cover == "" || (cover.Contains("steamstatic") && cover != g.ImageUrl);
        return g with
        {
            Status = string.IsNullOrEmpty(old["status"]?.ToString()) ? StatusFor(g) : "",
            NewCover = broken ? g.ImageUrl : ""
        };
    }

    [HttpPost("steam-wishlist")]
    public async Task<IActionResult> SteamWishlist(ImportRequest body)
    {
        try { return Ok(await import.SteamWishlistAsync(body.Account)); }
        catch (InvalidOperationException ex) { return Problem(ex.Message, statusCode: 400); }
        catch (HttpRequestException) { return Problem("Steam wishlist import failed. Try again.", statusCode: 502); }
    }

    [HttpDelete("{platform:regex(^(steam|psn|xbox)$)}")]
    public async Task<IActionResult> Unlink(string platform)
    {
        var token = Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
        try
        {
            var linked = (await store.ListAsync(token, User.FindFirst("sub")!.Value))
                .Where(i => string.Equals(i["platform"]?.ToString(), platform, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var batch in linked.Chunk(10))
                await Task.WhenAll(batch.Select(i => store.DeleteAsync(token, i["id"]!.ToString())));
            return Ok(new { removed = linked.Count });
        }
        catch (HttpRequestException) { return Problem("Unlinking failed. Try again.", statusCode: 502); }
    }

    [HttpPost("{platform:regex(^(steam|psn|xbox)$)}")]
    public async Task<IActionResult> Import(string platform, ImportRequest body)
    {
        var token = Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
        var userId = User.FindFirst("sub")!.Value;
        var label = platform.ToLowerInvariant() switch { "psn" => "PSN", "xbox" => "Xbox", _ => "Steam" };
        try
        {
            var games = label switch
            {
                "PSN" => await import.PsnAsync(body.Account),
                "Xbox" => await import.XboxAsync(body.Account),
                _ => await import.SteamAsync(body.Account)
            };
            // Match by title too, because the phone app may use different IDs
            static string Norm(object? s) => new((s?.ToString() ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            var have = new Dictionary<string, System.Text.Json.Nodes.JsonObject>();
            foreach (var i in (await store.ListAsync(token, userId)).Where(i => Norm(i["platform"]) == Norm(label)))
            {
                have[Norm(i["title"])] = i;
                have[Norm(i["externalId"])] = i;
            }
            var unique = games.DistinctBy(g => Norm(g.Title)).ToList();
            System.Text.Json.Nodes.JsonObject? Match(ImportedGame g) => have.GetValueOrDefault(Norm(g.ExternalId)) ?? have.GetValueOrDefault(Norm(g.Title));
            foreach (var batch in unique.Chunk(10))
                await Task.WhenAll(batch.Select(g => Match(g) is { } old
                    ? store.RefreshImportedAsync(token, old["id"]!.ToString(), Merge(g, old))
                    : store.CreateImportedAsync(token, userId, g with { Status = StatusFor(g) }, label)));
            var added = unique.Count(g => Match(g) is null);
            return Ok(new { added, updated = unique.Count - added, found = games.Count });
        }
        catch (InvalidOperationException ex) { return Problem(ex.Message, statusCode: 400); }
        catch (HttpRequestException) { return Problem($"{label} import failed. Try again.", statusCode: 502); }
    }
}
