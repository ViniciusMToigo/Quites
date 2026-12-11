using Microsoft.AspNetCore.Mvc;
using Quites.Application.Groups;
using Quites.Web.Common.Controllers;

namespace Quites.Api.Controllers;

/// <summary>Invite links (/join/{code} in the app): see who is inviting, then join.</summary>
[Route("api/invites")]
public sealed class InvitesController(IGroupService groups) : ApiControllerBase
{
    /// <summary>The group behind an invite code. 404 if the link is wrong or was replaced.</summary>
    [HttpGet("{code}")]
    [ProducesResponseType<InvitePreviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvitePreviewDto>> Preview(string code, CancellationToken cancellationToken) =>
        Ok(await groups.PreviewInviteAsync(CurrentUserId, code, cancellationToken));

    /// <summary>Joins the group behind an invite code (nothing changes if already a member).</summary>
    [HttpPost("{code}/join")]
    [ProducesResponseType<GroupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> Join(string code, CancellationToken cancellationToken) =>
        Ok(await groups.JoinAsync(CurrentUserId, code, cancellationToken));
}
