using System.Text.Json.Nodes;
using GeekShelf_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeekShelf_API.Controllers;

[ApiController, Authorize, Route("api/search")]
public class SearchController(IHttpClientFactory factory, IConfiguration config) : ControllerBase
{
    public record Result(string ExternalId, string Title, string ImageUrl, string Genres, string Summary, string Backdrop = "");

    [HttpGet]
    public async Task<IActionResult> Search(MediaType type, string q, string? id = null)
    {
        if (id is not null) return await DetailsAsync(type, id);
        try
        {
            if (type is MediaType.ANIME or MediaType.MANGA) return Ok(await AniListAsync(type, q));
            if (type == MediaType.COMIC_BOOK && !string.IsNullOrWhiteSpace(config["COMICVINE_API_KEY"])) return Ok(await ComicVineAsync(q));
            return await ProviderAsync(type, q);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            Console.WriteLine($"SEARCH {type} failed: {ex.Message}");
            return Problem("The search service did not respond properly. Try again.", statusCode: 502);
        }
    }

    // Extra details for the one result that was picked (games, movies and TV)
    private async Task<IActionResult> DetailsAsync(MediaType type, string id)
    {
        var genres = "";
        var backdrop = "";
        var safeId = Uri.EscapeDataString(id);
        try
        {
            var client = factory.CreateClient();
            if (type == MediaType.GAME && config["THEGAMESDB_API_KEY"] is { Length: > 0 } gameKey)
            {
                const string root = "https://api.thegamesdb.net/v1";
                var key = Uri.EscapeDataString(gameKey);
                var game = await client.GetFromJsonAsync<JsonNode>($"{root}/Games/ByGameID?apikey={key}&id={safeId}&fields=genres");
                var ids = game?["data"]?["games"]?[0]?["genres"] as JsonArray;
                if (ids is { Count: > 0 })
                {
                    var names = (await client.GetFromJsonAsync<JsonNode>($"{root}/Genres?apikey={key}"))?["data"]?["genres"];
                    genres = string.Join(", ", ids.Select(g => S(names?[S(g)]?["name"])).Where(n => n != ""));
                }
                var images = await client.GetFromJsonAsync<JsonNode>($"{root}/Games/Images?apikey={key}&games_id={safeId}&filter%5Btype%5D=fanart");
                var art = (images?["data"]?["images"] as JsonObject)?[id]?.AsArray().FirstOrDefault();
                if (art is not null) backdrop = S(images!["data"]!["base_url"]?["large"]) + S(art["filename"]);
            }
            else if (type is MediaType.MOVIE or MediaType.TV_SERIES && config["OMDB_API_KEY"] is { Length: > 0 } omdbKey)
            {
                var film = await client.GetFromJsonAsync<JsonNode>($"https://www.omdbapi.com/?apikey={Uri.EscapeDataString(omdbKey)}&i={safeId}");
                if (S(film?["Genre"]) is var found && found != "N/A") genres = found;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            Console.WriteLine($"SEARCH details {type} failed: {ex.Message}");
        }
        return Ok(new { genres, backdrop });
    }

    // Anime and manga, no key needed
    private async Task<IEnumerable<Result>> AniListAsync(MediaType type, string q)
    {
        var body = new
        {
            query = "query($q:String,$t:MediaType){Page(perPage:12){media(search:$q,type:$t){id idMal title{english romaji} coverImage{large} bannerImage genres description(asHtml:false)}}}",
            variables = new { q, t = type.ToString() }
        };
        using var response = await factory.CreateClient().PostAsJsonAsync("https://graphql.anilist.co", body);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonNode>();
        return (json?["data"]?["Page"]?["media"]?.AsArray() ?? []).Select(r => new Result(
            S(r!["idMal"] ?? r["id"]), S(r["title"]?["english"] ?? r["title"]?["romaji"]), S(r["coverImage"]?["large"]),
            Join(r["genres"], S), S(r["description"]), S(r["bannerImage"])));
    }

    // Comics only, used when a Comic Vine key is set
    private async Task<IEnumerable<Result>> ComicVineAsync(string q)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://comicvine.gamespot.com/api/search/?format=json&resources=volume&limit=12&query={Uri.EscapeDataString(q)}&api_key={Uri.EscapeDataString(config["COMICVINE_API_KEY"]!)}");
        request.Headers.UserAgent.ParseAdd("GeekShelf/1.0");
        using var response = await factory.CreateClient().SendAsync(request);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonNode>();
        return (json?["results"]?.AsArray() ?? []).Select(r => new Result(
            S(r!["id"]), S(r["name"]) + (S(r["start_year"]) is { Length: > 0 } year ? $" ({year})" : ""),
            S(r["image"]?["medium_url"]), "", S(r["deck"])));
    }

    private async Task<IActionResult> ProviderAsync(MediaType type, string q)
    {
        var term = Uri.EscapeDataString(q);
        var (url, keyName, keyParam) = type switch
        {
            MediaType.GAME => ($"https://api.thegamesdb.net/v1/Games/ByGameName?fields=overview&include=boxart&name={term}", "THEGAMESDB_API_KEY", "apikey"),
            MediaType.MOVIE => ($"https://www.omdbapi.com/?type=movie&s={term}", "OMDB_API_KEY", "apikey"),
            MediaType.TV_SERIES => ($"https://www.omdbapi.com/?type=series&s={term}", "OMDB_API_KEY", "apikey"),
            MediaType.COMIC_BOOK => ($"https://www.googleapis.com/books/v1/volumes?maxResults=12&printType=books&langRestrict=en&q={term}+subject:comics", "GOOGLE_BOOKS_API_KEY", "key"),
            _ => throw new InvalidOperationException("Unknown type")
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
