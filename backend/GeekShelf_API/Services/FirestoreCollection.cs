using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using GeekShelf_API.Models;

namespace GeekShelf_API.Services;

// Calls Firestore with the user's own token, so the security rules still apply
public class FirestoreCollection(HttpClient http)
{
    private const string Items = "documents/collectionItems";

    public async Task<List<JsonObject>> ListAsync(string token, string userId)
    {
        var query = new JsonObject { ["structuredQuery"] = new JsonObject {
            ["from"] = new JsonArray(new JsonObject { ["collectionId"] = "collectionItems" }),
            ["where"] = new JsonObject { ["fieldFilter"] = new JsonObject {
                ["field"] = new JsonObject { ["fieldPath"] = "userId" },
                ["op"] = "EQUAL",
                ["value"] = Text(userId) } } } };
        var rows = await SendAsync(token, HttpMethod.Post, "./documents:runQuery", query);
        return rows!.AsArray().Where(r => r?["document"] is not null).Select(r => Flatten(r!["document"]!)).ToList();
    }

    public async Task<JsonObject> CreateAsync(string token, string userId, ItemRequest item) =>
        Flatten((await SendAsync(token, HttpMethod.Post, Items, WithBackdrop(Document(userId, item), item.BackdropUrl)))!);

    public Task CreateImportedAsync(string token, string userId, ImportedGame game, string platform)
    {
        var body = Document(userId, new ItemRequest(MediaType.GAME, game.Title, game.ExternalId, game.ImageUrl, 0, "", null, 0, "", "", null));
        var fields = body["fields"]!.AsObject();
        fields["platform"] = Text(platform);
        foreach (var (name, value) in Stats(game)) fields[name] = value!.DeepClone();
        return SendAsync(token, HttpMethod.Post, Items, body);
    }

    // Writes only the stats, so ratings, notes and shelf stay as they are
    public Task RefreshImportedAsync(string token, string id, ImportedGame game)
    {
        var fields = Stats(game);
        if (fields.Count == 0) return Task.CompletedTask;
        var mask = string.Join("&", fields.Select(x => $"updateMask.fieldPaths={x.Key}"));
        return SendAsync(token, HttpMethod.Patch, $"{Items}/{id}?{mask}&currentDocument.exists=true", new JsonObject { ["fields"] = fields });
    }

    private static JsonObject Stats(ImportedGame game)
    {
        var fields = new JsonObject();
        if (game.Minutes > 0) fields["playtimeMinutes"] = new JsonObject { ["integerValue"] = game.Minutes.ToString() };
        if (game.Progress is { } progress) fields["progress"] = Number(progress);
        if (game.Genres != "") fields["genres"] = Text(game.Genres);
        if (game.Achievements != "") fields["achievements"] = Text(game.Achievements);
        if (game.LastPlayed != "") fields["lastPlayed"] = Text(game.LastPlayed);
        if (game.Backdrop != "") fields["backdropUrl"] = Text(game.Backdrop);
        if (game.Status != "") fields["status"] = Text(game.Status);
        if (game.NewCover != "") fields["imageUrl"] = Text(game.NewCover);
        return fields;
    }

    public async Task<JsonObject> UpdateAsync(string token, string userId, string id, ItemRequest item)
    {
        var body = WithBackdrop(Document(userId, item), item.BackdropUrl);
        var fields = body["fields"]!.AsObject();
        // Keep the item's existing shelf and position unless a shelf was sent
        if (item.ShelfId is null) { fields.Remove("shelfId"); fields.Remove("shelfPosition"); }
        var mask = string.Join("&", fields.Select(f => $"updateMask.fieldPaths={f.Key}"));
        return Flatten((await SendAsync(token, HttpMethod.Patch, $"{Items}/{id}?{mask}&currentDocument.exists=true", body))!);
    }

    public Task DeleteAsync(string token, string id) => SendAsync(token, HttpMethod.Delete, $"{Items}/{id}");

    private async Task<JsonNode?> SendAsync(string token, HttpMethod method, string url, JsonNode? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            Console.WriteLine($"FIRESTORE {(int)response.StatusCode} {method} {url}\nSENT: {body?.ToJsonString()}\nREPLY: {await response.Content.ReadAsStringAsync()}");
        response.EnsureSuccessStatusCode();
        return JsonNode.Parse(await response.Content.ReadAsStringAsync());
    }

    private static JsonObject Text(string? value) => new() { ["stringValue"] = value ?? "" };
    private static JsonObject Number(int value) => new() { ["integerValue"] = value.ToString() };

    private static JsonObject Document(string userId, ItemRequest item) => new() { ["fields"] = new JsonObject {
        ["userId"] = Text(userId),
        ["mediaType"] = Text(item.MediaType.ToString()),
        ["externalId"] = Text(item.ExternalId),
        ["title"] = Text(item.Title),
        ["imageUrl"] = Text(item.ImageUrl),
        ["rating"] = Number(item.Rating),
        ["comments"] = Text(item.Comments),
        ["shelfId"] = Text(item.ShelfId ?? DefaultShelf(item.MediaType)),
        ["shelfPosition"] = Number(item.ShelfPosition),
        ["status"] = Text(item.Status),
        ["genres"] = Text(item.Genres),
        ["progress"] = item.Progress is { } p ? Number(p) : new JsonObject { ["nullValue"] = null } } };

    // Only written when there is one, so an update never wipes existing artwork
    private static JsonObject WithBackdrop(JsonObject document, string? url)
    {
        if (!string.IsNullOrEmpty(url)) document["fields"]!["backdropUrl"] = Text(url);
        return document;
    }

    private static string DefaultShelf(MediaType type) => type switch
    {
        MediaType.GAME => "SHELF_TOP_ROOM1",
        MediaType.COMIC_BOOK => "SHELF_RIGHT_FACING",
        MediaType.MOVIE or MediaType.TV_SERIES => "SHELF_RIGHT_ROOM2",
        MediaType.ANIME => "SHELF_TOP_LEFT_ROOM2",
        _ => "SHELF_TOP_RIGHT_ROOM2"
    };

    private static JsonObject Flatten(JsonNode document)
    {
        var item = new JsonObject { ["id"] = document["name"]!.GetValue<string>().Split('/').Last() };
        foreach (var (key, value) in document["fields"]!.AsObject())
        {
            if (value?["stringValue"] is { } text) item[key] = text.GetValue<string>();
            else if (value?["integerValue"] is { } number) item[key] = long.Parse(number.GetValue<string>());
        }
        // Android documents store an empty "id" field, so set the real document id last
        item["id"] = document["name"]!.GetValue<string>().Split('/').Last();
        return item;
    }
}
