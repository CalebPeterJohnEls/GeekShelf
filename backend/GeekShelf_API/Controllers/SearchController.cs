using System.Text.Json.Nodes;
using GeekShelf_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeekShelf_API.Controllers;

[ApiController, Authorize, Route("api/search")]
public class SearchController(IHttpClientFactory factory, IConfiguration config) : ControllerBase
{
    public record Result(string ExternalId, string Title, string ImageUrl, string Genres, string Summary);

    [HttpGet]
    public async Task<IActionResult> Search(MediaType type, string q)
    {
        var term = Uri.EscapeDataString(q);
        var (url, keyName, keyParam) = type switch
        {
            MediaType.GAME => ($"https://api.thegamesdb.net/v1/Games/ByGameName?fields=overview&include=boxart&name={term}", "THEGAMESDB_API_KEY", "apikey"),
            MediaType.MOVIE => ($"https://www.omdbapi.com/?type=movie&s={term}", "OMDB_API_KEY", "apikey"),
            MediaType.TV_SERIES => ($"https://www.omdbapi.com/?type=series&s={term}", "OMDB_API_KEY", "apikey"),
            MediaType.COMIC_BOOK => ($"https://www.googleapis.com/books/v1/volumes?maxResults=12&q={term}", "GOOGLE_BOOKS_API_KEY", "key"),
            MediaType.ANIME => ($"https://api.jikan.moe/v4/anime?limit=12&q={term}", null, null),
            _ => ($"https://api.jikan.moe/v4/manga?limit=12&q={term}", (string?)null, (string?)null)
        };
        if (keyName is not null)
        {
            var key = config[keyName];
            if (string.IsNullOrWhiteSpace(key)) return Problem($"{keyName} is not set on the API.", statusCode: 503);
            url += $"&{keyParam}={Uri.EscapeDataString(key)}";
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("GeekShelf/1.0");
        using var response = await factory.CreateClient().SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return Problem($"The search provider returned {(int)response.StatusCode}.", statusCode: 502);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        var rows = type switch
        {
            MediaType.GAME => json["data"]?["games"],
            MediaType.MOVIE or MediaType.TV_SERIES => json["Search"],
            MediaType.COMIC_BOOK => json["items"],
            _ => json["data"]
        };
        return Ok((rows?.AsArray() ?? []).Take(12).Select(r => Map(type, r!, json)));
    }

    private static string S(JsonNode? n) => n?.ToString() ?? "";
    private static string Join(JsonNode? list, Func<JsonNode?, string> name) =>
        list is JsonArray items ? string.Join(", ", items.Select(name)) : "";

    private static Result Map(MediaType type, JsonNode r, JsonNode root)
    {
        switch (type)
        {
            case MediaType.GAME:
                var id = S(r["id"]);
                var boxart = root["include"]?["boxart"];
                var front = (boxart?["data"] as JsonObject)?[id]?.AsArray().FirstOrDefault(a => S(a?["side"]) == "front");
                var cover = front is null ? "" : S(boxart!["base_url"]?["medium"]) + S(front["filename"]);
                return new Result(id, S(r["game_title"]), cover, "", S(r["overview"]));
            case MediaType.MOVIE or MediaType.TV_SERIES:
                var poster = S(r["Poster"]);
                return new Result(S(r["imdbID"]), S(r["Title"]), poster == "N/A" ? "" : poster, "", "");
            case MediaType.COMIC_BOOK:
                var v = r["volumeInfo"];
                return new Result(S(r["id"]), S(v?["title"]),
                    S(v?["imageLinks"]?["thumbnail"]).Replace("http://", "https://"),
                    Join(v?["categories"], S), S(v?["description"]));
            default:
                return new Result(S(r["mal_id"]), S(r["title"]), S(r["images"]?["jpg"]?["image_url"]),
                    Join(r["genres"], g => S(g?["name"])), S(r["synopsis"]));
        }
    }
}
