using System.Net;
using System.Text.RegularExpressions;
using GeekShelf_API.Models;
using GeekShelf_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeekShelf_API.Controllers;

[ApiController, Authorize, Route("api/collection")]
public partial class CollectionController(FirestoreCollection store) : ControllerBase
{
    private string UserId => User.FindFirst("sub")!.Value;
    private string Token => Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();

    [GeneratedRegex("^[A-Za-z0-9_-]{1,128}$")]
    private static partial Regex ValidId();

    [HttpGet]
    public Task<IActionResult> List() => Run(async () => Ok(await store.ListAsync(Token, UserId)));

    [HttpPost]
    public Task<IActionResult> Create(ItemRequest item) =>
        Run(async () => StatusCode(201, await store.CreateAsync(Token, UserId, item)));

    [HttpPut("{id}")]
    public Task<IActionResult> Update(string id, ItemRequest item) => Run(async () =>
        await OwnsAsync(id) ? Ok(await store.UpdateAsync(Token, UserId, id, item)) : NotFound());

    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(string id) => Run(async () =>
    {
        if (!await OwnsAsync(id)) return NotFound();
        await store.DeleteAsync(Token, id);
        return NoContent();
    });

    // Checked here too, in case the database rules are looser than they should be
    private async Task<bool> OwnsAsync(string id) =>
        ValidId().IsMatch(id) && (await store.ListAsync(Token, UserId)).Any(i => i["id"]!.GetValue<string>() == id);

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (HttpRequestException ex)
        {
            return Problem("Firestore request failed.",
                statusCode: ex.StatusCode == HttpStatusCode.Forbidden ? 403 : 502);
        }
    }
}
