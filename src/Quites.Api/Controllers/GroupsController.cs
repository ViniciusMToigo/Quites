using Microsoft.AspNetCore.Mvc;
using Quites.Application.Groups;
using Quites.Web.Common.Controllers;

namespace Quites.Api.Controllers;

/// <summary>Groups of people who share expenses. Every action requires a valid access token.</summary>
[Route("api/groups")]
public sealed class GroupsController(IGroupService groups) : ApiControllerBase
{
    /// <summary>Lists the groups the current user belongs to.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<GroupSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GroupSummaryDto>>> ListMine(CancellationToken cancellationToken) =>
        Ok(await groups.ListMineAsync(CurrentUserId, cancellationToken));

    /// <summary>Creates a group. The current user becomes its first member and its manager.</summary>
    [HttpPost]
    [ProducesResponseType<GroupDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GroupDto>> Create(CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var group = await groups.CreateAsync(CurrentUserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { groupId = group.Id }, group);
    }

    /// <summary>Returns a group and its members. Only members can see it.</summary>
    [HttpGet("{groupId:guid}")]
    [ProducesResponseType<GroupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> Get(Guid groupId, CancellationToken cancellationToken) =>
        Ok(await groups.GetAsync(CurrentUserId, groupId, cancellationToken));

    /// <summary>
    /// Renames a group or changes its currency. Only its manager can do this, and the currency only
    /// while the group has no expenses (409 otherwise).
    /// </summary>
    [HttpPut("{groupId:guid}")]
    [ProducesResponseType<GroupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupDto>> Update(Guid groupId, UpdateGroupRequest request, CancellationToken cancellationToken) =>
        Ok(await groups.UpdateAsync(CurrentUserId, groupId, request, cancellationToken));

    /// <summary>Deletes a group with all its expenses. Only its manager can do this.</summary>
    [HttpDelete("{groupId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid groupId, CancellationToken cancellationToken)
    {
        await groups.DeleteAsync(CurrentUserId, groupId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Adds someone to the group by e-mail. Any member can do this. If the e-mail has no account yet, the
    /// person is invited: added as not confirmed and e-mailed a link to sign up (in the Accept-Language language).
    /// </summary>
    [HttpPost("{groupId:guid}/members")]
    [ProducesResponseType<GroupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> AddMember(Guid groupId, AddMemberRequest request, CancellationToken cancellationToken) =>
        Ok(await groups.AddMemberAsync(
            CurrentUserId, groupId, request, Request.Headers.AcceptLanguage.FirstOrDefault(), cancellationToken));

    /// <summary>
    /// Removes a member. With the current user's own id, they leave the group; only the manager can
    /// remove someone else (403). The person must have a zero balance (409). A group left without
    /// members is deleted.
    /// </summary>
    [HttpDelete("{groupId:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveMember(Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        await groups.RemoveMemberAsync(CurrentUserId, groupId, userId, cancellationToken);
        return NoContent();
    }

    /// <summary>Hands the group over to another member. Only the current manager can do this.</summary>
    [HttpPut("{groupId:guid}/owner")]
    [ProducesResponseType<GroupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> TransferOwnership(
        Guid groupId, TransferOwnershipRequest request, CancellationToken cancellationToken) =>
        Ok(await groups.TransferOwnershipAsync(CurrentUserId, groupId, request, cancellationToken));

    /// <summary>
    /// The group's invite code (created the first time): the app shares the link /join/{code}, and
    /// whoever opens it joins. Any member can get it.
    /// </summary>
    [HttpGet("{groupId:guid}/invite")]
    [ProducesResponseType<InviteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InviteDto>> GetInvite(Guid groupId, CancellationToken cancellationToken) =>
        Ok(await groups.GetInviteAsync(CurrentUserId, groupId, cancellationToken));

    /// <summary>Replaces the invite code, so links shared before stop working. Manager only.</summary>
    [HttpPost("{groupId:guid}/invite")]
    [ProducesResponseType<InviteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InviteDto>> ResetInvite(Guid groupId, CancellationToken cancellationToken) =>
        Ok(await groups.ResetInviteAsync(CurrentUserId, groupId, cancellationToken));
}
