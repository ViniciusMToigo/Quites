namespace Quites.Application.Balances;

/// <summary>Positive amount: the member is owed money. Negative: the member owes money.</summary>
public sealed record MemberBalanceDto(Guid UserId, string Name, decimal Amount);

/// <summary>
/// ToPixKey: where to pay with Pix. Only on the current user's own payments, in groups in Brazilian reais,
/// when the person receiving set a Pix key; null otherwise (nobody else sees it).
/// </summary>
public sealed record TransferDto(
    Guid FromUserId, string FromName, Guid ToUserId, string ToName, decimal Amount, string? ToPixKey = null);

public sealed record GroupBalancesDto(
    Guid GroupId,
    IReadOnlyList<MemberBalanceDto> Balances,
    IReadOnlyList<TransferDto> SuggestedTransfers);
