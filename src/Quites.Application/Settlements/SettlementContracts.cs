using Quites.Domain.Settlements;

namespace Quites.Application.Settlements;

/// <summary>"<paramref name="FromUserId"/> paid <paramref name="ToUserId"/>", in the group's currency.</summary>
public sealed record SettlementRequest(Guid FromUserId, Guid ToUserId, decimal Amount, DateOnly Date);

public sealed record SettlementDto(Guid Id, Guid GroupId, Guid FromUserId, Guid ToUserId, decimal Amount, DateOnly Date)
{
    public static SettlementDto From(Settlement settlement)
    {
        ArgumentNullException.ThrowIfNull(settlement);

        return new SettlementDto(
            settlement.Id, settlement.GroupId, settlement.FromUserId, settlement.ToUserId, settlement.Amount, settlement.Date);
    }
}
