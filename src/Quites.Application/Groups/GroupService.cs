using FluentValidation;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Application.Users;
using Quites.Domain.Balances;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Application.Groups;

public sealed class GroupService(
    IGroupRepository groups,
    IUserRepository users,
    IExpenseRepository expenses,
    ISettlementRepository settlements,
    IUnitOfWork unitOfWork,
    IValidator<CreateGroupRequest> createValidator,
    IValidator<UpdateGroupRequest> updateValidator,
    IValidator<AddMemberRequest> addMemberValidator,
    IValidator<TransferOwnershipRequest> transferValidator) : IGroupService
{
    public async Task<GroupDto> CreateAsync(Guid currentUserId, CreateGroupRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var group = Group.Create(request.Name, currentUserId, request.Currency);
        groups.Add(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(group, cancellationToken);
    }

    public async Task<IReadOnlyList<GroupSummaryDto>> ListMineAsync(Guid currentUserId, CancellationToken cancellationToken)
    {
        var myGroups = await groups.GetForUserAsync(currentUserId, cancellationToken);

        return myGroups
            .Select(g => new GroupSummaryDto(g.Id, g.Name, g.Members.Count, g.Currency))
            .ToList();
    }

    public async Task<GroupDto> GetAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        return await ToDtoAsync(group, cancellationToken);
    }

    public async Task<GroupDto> UpdateAsync(Guid currentUserId, Guid groupId, UpdateGroupRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await GetForOwnerAsync(groupId, currentUserId, cancellationToken);

        var currency = request.Currency?.Trim().ToUpperInvariant();
        if (currency is not null
            && currency != group.Currency
            && (await expenses.AnyInGroupAsync(group.Id, cancellationToken)
                || await settlements.AnyInGroupAsync(group.Id, cancellationToken)))
        {
            throw new ConflictException("The currency can only change while the group has no expenses or payments.");
        }

        group.Rename(request.Name);
        if (currency is not null)
        {
            group.ChangeCurrency(currency);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(group, cancellationToken);
    }

    public async Task DeleteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await GetForOwnerAsync(groupId, currentUserId, cancellationToken);
        groups.Remove(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<GroupDto> AddMemberAsync(Guid currentUserId, Guid groupId, AddMemberRequest request, CancellationToken cancellationToken)
    {
        await addMemberValidator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);

        var email = User.NormalizeEmail(request.Email);
        var user = await users.GetByEmailAsync(email, cancellationToken)
            ?? throw new NotFoundException("User", email);

        // Demo copies are sealed off: a demo visitor can only add the people of their own copy, and real
        // users never see demo people. So the copy can be deleted cleanly, and nobody is spammed into one.
        var me = await users.GetByIdAsync(currentUserId, cancellationToken);
        if (me?.DemoSandboxId != user.DemoSandboxId)
        {
            throw new NotFoundException("User", email);
        }

        group.AddMember(user.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(group, cancellationToken);
    }

    public async Task RemoveMemberAsync(Guid currentUserId, Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        var leaving = userId == currentUserId;
        var group = leaving
            ? await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken)
            : await GetForOwnerAsync(groupId, currentUserId, cancellationToken);

        if (!group.IsMember(userId))
        {
            throw new NotFoundException("Member", userId);
        }

        var groupExpenses = await expenses.GetByGroupAsync(group.Id, cancellationToken);
        var groupSettlements = await settlements.GetByGroupAsync(group.Id, cancellationToken);
        var balance = BalanceCalculator.Calculate([userId], groupExpenses, groupSettlements)
            .Single(b => b.UserId == userId).Amount;
        if (balance != 0m)
        {
            throw new ConflictException(leaving
                ? "You still owe or are owed money in this group. Record the payments before leaving."
                : "This person still owes or is owed money in this group. Record the payments before removing them.");
        }

        group.RemoveMember(userId);
        if (!group.HasMembers)
        {
            groups.Remove(group);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<GroupDto> TransferOwnershipAsync(
        Guid currentUserId, Guid groupId, TransferOwnershipRequest request, CancellationToken cancellationToken)
    {
        await transferValidator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await GetForOwnerAsync(groupId, currentUserId, cancellationToken);
        group.TransferOwnership(request.UserId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(group, cancellationToken);
    }

    /// <summary>Members who don't manage the group can see it (403), outsiders can't (404).</summary>
    private async Task<Group> GetForOwnerAsync(Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, userId, cancellationToken);

        if (group.OwnerUserId != userId)
        {
            throw new ForbiddenException("Only the group's manager can perform this action.");
        }

        return group;
    }

    private async Task<GroupDto> ToDtoAsync(Group group, CancellationToken cancellationToken)
    {
        var members = await users.GetByIdsAsync(group.Members.Select(m => m.UserId), cancellationToken);

        return new GroupDto(
            group.Id,
            group.Name,
            group.OwnerUserId,
            members.OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase).Select(UserDto.From).ToList(),
            group.Currency);
    }
}
