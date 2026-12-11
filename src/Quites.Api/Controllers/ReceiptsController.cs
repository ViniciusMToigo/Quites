using Microsoft.AspNetCore.Mvc;
using Quites.Application.Expenses;
using Quites.Web.Common.Controllers;

namespace Quites.Api.Controllers;

/// <summary>The receipt (photo or PDF) attached to an expense. Any member of the group can manage it.</summary>
[Route("api/expenses/{expenseId:guid}/receipt")]
public sealed class ReceiptsController(IReceiptService receipts) : ApiControllerBase
{
    /// <summary>
    /// Attaches a receipt, replacing any previous one: multipart form with a "file" field (JPEG, PNG, WebP
    /// or PDF, up to 5 MB). 400 wrong type or size, 403 demo, 503 storage not configured.
    /// </summary>
    [HttpPut]
    [RequestSizeLimit(ReceiptService.MaxBytes + 64 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ExpenseDto>> Attach(Guid expenseId, IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return Ok(await receipts.AttachAsync(
            CurrentUserId, expenseId, content, file.ContentType, file.Length, cancellationToken));
    }

    /// <summary>The receipt file itself. 404 if the expense has none.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid expenseId, CancellationToken cancellationToken)
    {
        var receipt = await receipts.GetAsync(CurrentUserId, expenseId, cancellationToken);
        return File(receipt.Content, receipt.ContentType);
    }

    /// <summary>Removes the receipt.</summary>
    [HttpDelete]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseDto>> Remove(Guid expenseId, CancellationToken cancellationToken) =>
        Ok(await receipts.RemoveAsync(CurrentUserId, expenseId, cancellationToken));
}
