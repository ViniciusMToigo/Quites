using Microsoft.AspNetCore.Mvc;
using Quites.Application.Settlements;
using Quites.Web.Common.Controllers;

namespace Quites.Api.Controllers;

/// <summary>
/// Payments between members to settle up ("Bob paid Alice"). Recorded and listed under their group
/// (/api/groups/{groupId}/settlements), addressed by id afterwards (/api/settlements/{settlementId}).
/// </summary>
[Route("api")]
public sealed class SettlementsController(ISettlementService settlements) : ApiControllerBase
{
    /// <summary>Lists the group's payments, newest first.</summary>
    [HttpGet("groups/{groupId:guid}/settlements")]
    [ProducesResponseType<IReadOnlyList<SettlementDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SettlementDto>>> List(Guid groupId, CancellationToken cancellationToken) =>
        Ok(await settlements.ListAsync(CurrentUserId, groupId, cancellationToken));

    /// <summary>
    /// Records that one member paid another. The balances update right away. The payer must owe money,
    /// the receiver must be owed money, and the amount can't be more than either (409 otherwise).
    /// </summary>
    [HttpPost("groups/{groupId:guid}/settlements")]
    [ProducesResponseType<SettlementDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettlementDto>> Create(Guid groupId, SettlementRequest request, CancellationToken cancellationToken)
    {
        var settlement = await settlements.CreateAsync(CurrentUserId, groupId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { settlementId = settlement.Id }, settlement);
    }

    /// <summary>Returns one payment.</summary>
    [HttpGet("settlements/{settlementId:guid}")]
    [ProducesResponseType<SettlementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettlementDto>> Get(Guid settlementId, CancellationToken cancellationToken) =>
        Ok(await settlements.GetAsync(CurrentUserId, settlementId, cancellationToken));

    /// <summary>Deletes a payment recorded by mistake.</summary>
    [HttpDelete("settlements/{settlementId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid settlementId, CancellationToken cancellationToken)
    {
        await settlements.DeleteAsync(CurrentUserId, settlementId, cancellationToken);
        return NoContent();
    }
}
