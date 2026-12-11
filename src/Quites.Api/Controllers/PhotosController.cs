using Microsoft.AspNetCore.Mvc;
using Quites.Application.Groups;
using Quites.Application.Photos;
using Quites.Application.Users;
using Quites.Web.Common.Controllers;

namespace Quites.Api.Controllers;

/// <summary>
/// Profile photos and group cover photos: JPEG, PNG or WebP up to 2 MB, sent as multipart "file".
/// Reading them needs the token too, so the app fetches them and adds ?v={photoId} to the address.
/// </summary>
[Route("api")]
public sealed class PhotosController(IPhotoService photos) : ApiControllerBase
{
    private const long MaxRequest = PhotoService.MaxBytes + 64 * 1024;

    /// <summary>Sets the current user's photo. Returns their profile.</summary>
    [HttpPut("me/photo")]
    [RequestSizeLimit(MaxRequest)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<UserDto>> SetMine(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return Ok(await photos.SetMyPhotoAsync(CurrentUserId, content, file.ContentType, file.Length, cancellationToken));
    }

    [HttpDelete("me/photo")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> RemoveMine(CancellationToken cancellationToken) =>
        Ok(await photos.RemoveMyPhotoAsync(CurrentUserId, cancellationToken));

    /// <summary>Someone's photo: their own, or of someone in a shared group. 404 otherwise or without one.</summary>
    [HttpGet("users/{userId:guid}/photo")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(Guid userId, CancellationToken cancellationToken)
    {
        var photo = await photos.GetUserPhotoAsync(CurrentUserId, userId, cancellationToken);
        return File(photo.Content, photo.ContentType);
    }

    /// <summary>Sets the group's cover photo. Manager only.</summary>
    [HttpPut("groups/{groupId:guid}/photo")]
    [RequestSizeLimit(MaxRequest)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SetGroup(Guid groupId, IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        await photos.SetGroupPhotoAsync(CurrentUserId, groupId, content, file.ContentType, file.Length, cancellationToken);
        return NoContent();
    }

    /// <summary>Removes the group's cover photo. Manager only.</summary>
    [HttpDelete("groups/{groupId:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveGroup(Guid groupId, CancellationToken cancellationToken)
    {
        await photos.RemoveGroupPhotoAsync(CurrentUserId, groupId, cancellationToken);
        return NoContent();
    }

    /// <summary>The group's cover photo, for its members.</summary>
    [HttpGet("groups/{groupId:guid}/photo")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetGroup(Guid groupId, CancellationToken cancellationToken)
    {
        var photo = await photos.GetGroupPhotoAsync(CurrentUserId, groupId, cancellationToken);
        return File(photo.Content, photo.ContentType);
    }
}
