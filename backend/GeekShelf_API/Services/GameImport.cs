using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Xml;

namespace GeekShelf_API.Services;

public record ImportedGame(string ExternalId, string Title, string ImageUrl, long Minutes,
    int? Progress = null, string Genres = "", string Achievements = "", string LastPlayed = "",
    string Backdrop = "", string Status = "", string NewCover = "", string Description = "", string Released = "",
    string Price = "", string OriginalPrice = "", int Discount = 0);

public class GameImport(HttpClient http, IConfiguration config)
{
    private static string S(JsonNode? n) => n?.ToString() ?? "";

    public async Task<List<ImportedGame>> SteamAsync(string input)
    {
        var key = config["STEAM_API_KEY"] ?? throw new InvalidOperationException("STEAM_API_KEY is not set on the API.");
        var id = input.Trim().TrimEnd('/').Split('/').Last();
        const string root = "https://api.steampowered.com";
        if (id.Length != 17 || !id.All(char.IsAsciiDigit))
        {
            var found = await http.GetFromJsonAsync<JsonNode>($"{root}/ISteamUser/ResolveVanityURL/v1/?key={key}&vanityurl={Uri.EscapeDataString(id)}");
            id = S(found?["response"]?["steamid"]);
            if (id == "") throw new InvalidOperationException("Steam profile not found. Paste your profile link.");
        }
        var owned = await http.GetFromJsonAsync<JsonNode>($"{root}/IPlayerService/GetOwnedGames/v1/?key={key}&steamid={id}&include_appinfo=1&include_played_free_games=1");
        var games = owned?["response"]?["games"]?.AsArray()
            ?? throw new InvalidOperationException("No games visible. In Steam privacy settings, set Game details to Public.");
        var list = games.Select(g => new ImportedGame($"steam:{g!["appid"]}", S(g["name"]),
            $"https://cdn.cloudflare.steamstatic.com/steam/apps/{g["appid"]}/header.jpg",
            (long?)g["playtime_forever"] ?? 0,
            Backdrop: $"https://cdn.cloudflare.steamstatic.com/steam/apps/{g["appid"]}/library_hero.jpg",
            LastPlayed: (long?)g["rtime_last_played"] is > 0 and var t ? DateTimeOffset.FromUnixTimeSeconds(t).ToString("yyyy-MM-dd") : "")).ToList();

        list = await WithoutSoftwareAsync(list);

        // Newer games have no header at the standard address, so ask the store for the real one
        var lookups = 0;
        foreach (var batch in list.Chunk(10).ToList())
            foreach (var game in await Task.WhenAll(batch.Select(async game =>
            {
                using var head = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, game.ImageUrl));
                if (head.IsSuccessStatusCode || Interlocked.Increment(ref lookups) > 40) return game;
                var app = game.ExternalId[6..];
                using var details = await http.GetAsync($"https://store.steampowered.com/api/appdetails?appids={app}");
                if (!details.IsSuccessStatusCode) return game;
                var url = S((await details.Content.ReadFromJsonAsync<JsonNode>())?[app]?["data"]?["header_image"]);
                return url == "" ? game : game with { ImageUrl = url };
            })))
                list[list.FindIndex(x => x.ExternalId == game.ExternalId)] = game;

        // Achievements take one request per game, so only the 100 most played are checked
        var top = list.Where(g => g.Minutes > 0).OrderByDescending(g => g.Minutes).Take(100).ToList();
        foreach (var batch in top.Chunk(10))
        {
            var results = await Task.WhenAll(batch.Select(async game =>
            {
                using var response = await http.GetAsync($"{root}/ISteamUserStats/GetPlayerAchievements/v1/?key={key}&steamid={id}&appid={game.ExternalId[6..]}");
                if (!response.IsSuccessStatusCode) return game;
                var all = (await response.Content.ReadFromJsonAsync<JsonNode>())?["playerstats"]?["achievements"]?.AsArray();
                if (all is null || all.Count == 0) return game;
                var done = all.Count(a => (int?)a?["achieved"] == 1);
                return game with { Progress = done * 100 / all.Count, Achievements = $"{done}/{all.Count}" };
            }));
            foreach (var game in results) list[list.FindIndex(g => g.ExternalId == game.ExternalId)] = game;
        }
        return list;
    }

    public async Task<List<ImportedGame>> SteamWishlistAsync(string input)
    {
        var key = config["STEAM_API_KEY"] ?? throw new InvalidOperationException("STEAM_API_KEY is not set on the API.");
        const string root = "https://api.steampowered.com";
        var id = input.Trim().TrimEnd('/').Split('/').Last();
        if (id.Length != 17 || !id.All(char.IsAsciiDigit))
        {
            var found = await http.GetFromJsonAsync<JsonNode>($"{root}/ISteamUser/ResolveVanityURL/v1/?key={key}&vanityurl={Uri.EscapeDataString(id)}");
            id = S(found?["response"]?["steamid"]);
            if (id == "") throw new InvalidOperationException("Steam profile not found. Paste your profile link.");
        }
        var wishlist = await http.GetFromJsonAsync<JsonNode>($"{root}/IWishlistService/GetWishlist/v1/?steamid={id}");
        var apps = wishlist?["response"]?["items"]?.AsArray().Select(i => (long)i!["appid"]!).ToList()
            ?? throw new InvalidOperationException("No wishlist visible. Check it isn't empty and your Steam profile is Public.");
        var games = new List<ImportedGame>();
        foreach (var batch in apps.Chunk(100))
        {
            var query = System.Text.Json.JsonSerializer.Serialize(new
            {
                ids = batch.Select(appid => new { appid }),
                context = new { language = "english", country_code = "ZA" },
                data_request = new { include_assets = true, include_basic_info = true, include_release = true }
            });
            var store = await http.GetFromJsonAsync<JsonNode>($"{root}/IStoreBrowseService/GetItems/v1/?input_json={Uri.EscapeDataString(query)}");
            foreach (var item in store?["response"]?["store_items"]?.AsArray() ?? [])
            {
                var format = S(item?["assets"]?["asset_url_format"]);
                var header = S(item?["assets"]?["header"]);
                if (S(item?["name"]) == "") continue;
                // Genre names only come from the store page, which is rate limited
                var genres = "";
                if (games.Count < 40)
                {
                    using var details = await http.GetAsync($"https://store.steampowered.com/api/appdetails?appids={item!["appid"]}&filters=genres");
                    if (details.IsSuccessStatusCode)
                    {
                        var data = (await details.Content.ReadFromJsonAsync<JsonNode>())?[S(item["appid"])]?["data"];
                        if (data is JsonObject && data["genres"] is JsonArray list)
                            genres = string.Join(", ", list.Select(x => S(x?["description"])));
                    }
                }
                var released = (long?)item?["release"]?["steam_release_date"] is > 0 and var t
                    ? DateTimeOffset.FromUnixTimeSeconds(t).ToString("yyyy-MM-dd") : "";
                games.Add(new ImportedGame($"steam-wish:{item!["appid"]}", S(item["name"]),
                    format == "" || header == "" ? "" : "https://shared.akamai.steamstatic.com/store_item_assets/" + format.Replace("${FILENAME}", header), 0,
                    Backdrop: $"https://cdn.cloudflare.steamstatic.com/steam/apps/{item["appid"]}/library_hero.jpg",
                    Genres: genres, Released: released,
                    Description: S(item["basic_info"]?["short_description"]),
                    Price: (bool?)item["is_free"] == true ? "Free" : S(item["best_purchase_option"]?["formatted_final_price"]),
                    OriginalPrice: S(item["best_purchase_option"]?["formatted_original_price"]),
                    Discount: (int?)item["best_purchase_option"]?["discount_pct"] ?? 0));
            }
        }
        return games;
    }

    public async Task<List<ImportedGame>> XboxAsync(string gamertag)
    {
        var key = config["OPENXBL_API_KEY"] ?? throw new InvalidOperationException("OPENXBL_API_KEY is not set on the API.");
        async Task<JsonNode> Get(string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.xbl.io/v2/" + path);
            request.Headers.Add("X-Authorization", key);
            request.Headers.Accept.ParseAdd("application/json");
            using var response = await http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"XBOX {(int)response.StatusCode} {path}\n{text}");
                throw new InvalidOperationException($"OpenXBL returned {(int)response.StatusCode}. See the API window.");
            }
            var json = JsonNode.Parse(text)!;
            return json["content"] ?? json;
        }

        // Classic gamertags have no suffix; newer ones look like Name#1234
        var name = gamertag.Trim();
        var reply = await Get($"search/{Uri.EscapeDataString(name.Split('#')[0])}");
        var people = reply["people"]?.AsArray();
        if (people is null || people.Count == 0)
        {
            reply = await Get($"friends/search?gt={Uri.EscapeDataString(name)}");
            people = reply["people"]?.AsArray() ?? reply["profileUsers"]?.AsArray();
        }
        // Prefer an exact match, so a similar gamertag is never imported
        var wanted = name.Replace("#", "");
        var person = people?.FirstOrDefault(p => S(p?["gamertag"]).Equals(wanted, StringComparison.OrdinalIgnoreCase)
            || S(p?["uniqueModernGamertag"]).Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? (people?.Count == 1 ? people[0] : null);
        var xuid = S(person?["xuid"] ?? person?["id"]);
        if (xuid == "")
        {
            Console.WriteLine($"XBOX no match for {name}\n{reply.ToJsonString()}");
            throw new InvalidOperationException("Gamertag not found. See the API window for the XBOX line.");
        }

        var titles = (await Get($"titles/{xuid}"))["titles"]?.AsArray() ?? [];
        var games = titles.Where(t => S(t?["type"]) == "Game").Select(t =>
        {
            string Https(string url) => url.Replace("http://", "https://");
            var art = (t!["images"] as JsonArray)?.FirstOrDefault(i => S(i?["type"]) is "SuperHeroArt" or "TitledHeroArt");
            var earned = (int?)t["achievement"]?["currentAchievements"] ?? 0;
            var total = (int?)t["achievement"]?["totalAchievements"] ?? 0;
            return new ImportedGame($"xbox:{S(t["titleId"])}", S(t["name"]), Https(S(t["displayImage"])), 0,
                Progress: (int?)(double?)t["achievement"]?["progressPercentage"],
                Achievements: total > 0 ? $"{earned}/{total}" : "",
                LastPlayed: S(t["titleHistory"]?["lastTimePlayed"]).Split('T')[0],
                Backdrop: Https(S(art?["url"])));
        }).ToList();
        return games.Count > 0 ? games
            : throw new InvalidOperationException("No games visible. Check the Xbox privacy settings for game history.");
    }

    private static bool IsApp(string name) => new[] { "Apple TV", "Netflix", "YouTube", "Spotify", "Disney+", "Prime Video",
        "Amazon Prime Video", "Twitch", "Crunchyroll", "Showmax", "Plex", "Media Player" }.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

    // Steam's library mixes software and videos in with games
    private async Task<List<ImportedGame>> WithoutSoftwareAsync(List<ImportedGame> list)
    {
        var skip = new HashSet<string>();
        foreach (var batch in list.Chunk(100))
        {
            var query = System.Text.Json.JsonSerializer.Serialize(new
            {
                ids = batch.Select(g => new { appid = long.Parse(g.ExternalId[6..]) }),
                context = new { language = "english", country_code = "ZA" },
                data_request = new { include_basic_info = true }
            });
            using var response = await http.GetAsync($"https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json={Uri.EscapeDataString(query)}");
            if (!response.IsSuccessStatusCode) continue;
            var json = await response.Content.ReadFromJsonAsync<JsonNode>();
            foreach (var item in json?["response"]?["store_items"]?.AsArray() ?? [])
                // 3 movie, 5 guide, 6 software, 7 video, 8 series, 9 episode, 10 hardware, 11 music
                if ((int?)item?["type"] is 3 or (>= 5 and <= 11)) skip.Add($"steam:{item!["appid"]}");
        }
        foreach (var game in list.Where(g => skip.Contains(g.ExternalId))) Console.WriteLine($"Skipped non-game: {game.Title}");
        return list.Where(g => !skip.Contains(g.ExternalId)).ToList();
    }

    public async Task<List<ImportedGame>> PsnAsync(string onlineId)
    {
        var token = await PsnTokenAsync();
        const string root = "https://m.np.playstation.com/api";
        var name = onlineId.Trim();
        // Direct lookup by PSN ID first; search is only a fallback
        var profile = await PsnAsync(token, HttpMethod.Get,
            $"https://us-prof.np.community.playstation.net/userProfile/v1/users/{Uri.EscapeDataString(name)}/profile2?fields=accountId,onlineId");
        var accountId = S(profile?["profile"]?["accountId"]);
        if (accountId == "")
        {
            var search = await PsnAsync(token, HttpMethod.Post, $"{root}/search/v1/universalSearch",
                JsonContent.Create(new { searchTerm = name, domainRequests = new[] { new { domain = "SocialAllAccounts" } } }));
            accountId = S(search?["domainResponses"]?[0]?["results"]?.AsArray()
                .Select(r => r?["socialMetadata"])
                .FirstOrDefault(m => S(m?["onlineId"]).Equals(name, StringComparison.OrdinalIgnoreCase))?["accountId"]);
        }
        if (accountId == "") throw new InvalidOperationException("PSN ID not found. See the API window for Sony's reply.");

        // Played games give playtime and genres; the trophy list gives progress
        var played = await PsnAsync(token, HttpMethod.Get, $"{root}/gamelist/v2/users/{accountId}/titles?limit=200");
        var trophies = await PsnAsync(token, HttpMethod.Get, $"{root}/trophy/v1/users/{accountId}/trophyTitles?limit=800");
        static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        static int Total(JsonNode? t) => t is JsonObject o ? o.Sum(p => (int?)p.Value ?? 0) : 0;
        var byTitle = (trophies?["trophyTitles"]?.AsArray() ?? [])
            .GroupBy(t => Norm(S(t?["trophyTitleName"])))
            .ToDictionary(x => x.Key, x => x.MaxBy(t => (int?)t?["progress"] ?? 0)!);
        ImportedGame Trophies(ImportedGame game) => byTitle.TryGetValue(Norm(game.Title), out var t)
            ? game with { Progress = (int?)t["progress"], Achievements = $"{Total(t["earnedTrophies"])}/{Total(t["definedTrophies"])}" }
            : game;

        static string Art(JsonNode? images) => new[] { "GAMEHUB_COVER_ART", "BACKGROUND_LAYER_ART", "FOUR_BY_THREE_BANNER" }
            .Select(type => S((images as JsonArray)?.FirstOrDefault(i => S(i?["type"]) == type)?["url"]))
            .FirstOrDefault(url => url != "") ?? "";

        var games = (played?["titles"]?.AsArray() ?? [])
            // Media apps have categories such as "videoservice" rather than "game"
            .Where(x => S(x?["category"]) is var c && (c is "" or "unknown" || c.Contains("game", StringComparison.OrdinalIgnoreCase)))
            .Where(x => !IsApp(S(x?["name"])))
            .Select(x => Trophies(new ImportedGame(
            $"psn:{S(x?["name"])}", S(x?["name"]), S(x?["imageUrl"]),
            S(x?["playDuration"]) is { Length: > 0 } d ? (long)XmlConvert.ToTimeSpan(d).TotalMinutes : 0,
            Genres: string.Join(", ", (x?["concept"]?["genres"]?.AsArray() ?? [])
                .Select(n => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(S(n).Replace('_', ' ').ToLowerInvariant()))),
            LastPlayed: S(x?["lastPlayedDateTime"]).Split('T')[0],
            Backdrop: Art(x?["concept"]?["media"]?["images"])))).ToList();
        if (games.Count == 0)
            games = byTitle.Values.Select(t => Trophies(new ImportedGame($"psn:{S(t["trophyTitleName"])}",
                S(t["trophyTitleName"]), S(t["trophyTitleIconUrl"]), 0))).ToList();
        return games.Count > 0 ? games
            : throw new InvalidOperationException("No games visible. Make your games and trophies visible to Anyone on PSN.");
    }

    private async Task<JsonNode?> PsnAsync(string token, HttpMethod method, string url, HttpContent? body = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.AcceptLanguage.ParseAdd("en-US");
        using var response = await http.SendAsync(request);
        // A private list answers with an error status
        if (!response.IsSuccessStatusCode)
            Console.WriteLine($"PSN {(int)response.StatusCode} {url}\n{await response.Content.ReadAsStringAsync()}");
        return response.IsSuccessStatusCode ? JsonNode.Parse(await response.Content.ReadAsStringAsync()) : null;
    }

    // One server-side token serves every user, so they only type their PSN ID
    private async Task<string> PsnTokenAsync()
    {
        var npsso = config["PSN_NPSSO"] ?? throw new InvalidOperationException("PSN_NPSSO is not set on the API.");
        const string auth = "https://ca.account.sony.com/api/authz/v3/oauth";
        const string redirect = "com.scee.psxandroid.scecompcall://redirect";
        using var noRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        using var first = new HttpRequestMessage(HttpMethod.Get, $"{auth}/authorize?access_type=offline&client_id=09515159-7237-4370-9b40-3806e67c0891&redirect_uri={Uri.EscapeDataString(redirect)}&response_type=code&scope=psn%3Amobile.v2.core%20psn%3Aclientapp");
        first.Headers.Add("Cookie", $"npsso={npsso}");
        using var redirected = await noRedirect.SendAsync(first);
        var code = System.Web.HttpUtility.ParseQueryString(redirected.Headers.Location?.Query ?? "")["code"]
            ?? throw new InvalidOperationException("The server's PSN token has expired. Set a new PSN_NPSSO.");
        using var exchange = new HttpRequestMessage(HttpMethod.Post, $"{auth}/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
                { ["code"] = code, ["redirect_uri"] = redirect, ["grant_type"] = "authorization_code", ["token_format"] = "jwt" })
        };
        exchange.Headers.Authorization = new AuthenticationHeaderValue("Basic", "MDk1MTUxNTktNzIzNy00MzcwLTliNDAtMzgwNmU2N2MwODkxOnVjUGprYTV0bnRCMktxc1A=");
        using var response = await noRedirect.SendAsync(exchange);
        response.EnsureSuccessStatusCode();
        return S((await response.Content.ReadFromJsonAsync<JsonNode>())?["access_token"]);
    }
}
