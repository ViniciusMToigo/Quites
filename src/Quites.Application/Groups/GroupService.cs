using FluentValidation;
using Quites.Application.Abstractions.Email;
using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Expenses;
using Quites.Application.Photos;
using Quites.Application.Auth;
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
    IValidator<TransferOwnershipRequest> transferValidator,
    IEmailSender emailSender,
    IAppLinks appLinks,
    IFileStorage receipts,
    ILogger<GroupService> logger) : IGroupService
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
            .Select(g => new GroupSummaryDto(g.Id, g.Name, g.Members.Count, g.Currency, PhotoService.PhotoIdOf(g.PhotoKey)))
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
        var receiptKeys = await ReceiptService.ReceiptKeysOfGroupAsync(expenses, group.Id, cancellationToken);
        groups.Remove(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteAllQuietlyAsync(receipts, logger, [.. receiptKeys, .. OwnFiles(group)], cancellationToken);
    }

    public async Task<GroupDto> AddMemberAsync(
        Guid currentUserId, Guid groupId, AddMemberRequest request, string? language, CancellationToken cancellationToken)
    {
        await addMemberValidator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        var me = await users.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("User", currentUserId);

        var email = User.NormalizeEmail(request.Email);
        var user = await users.GetByEmailAsync(email, cancellationToken);

        // Demo copies are sealed off: a demo visitor can only add the people of their own copy, and real
        // users never see demo people. So the copy can be deleted cleanly, and nobody is spammed into one.
        if (me.IsDemo || user?.IsDemo == true)
        {
            if (user is null || me.DemoSandboxId != user.DemoSandboxId)
            {
                throw new NotFoundException("User", email);
            }
        }
        else if (user is null)
        {
            // No account yet: they are invited, and join for real by signing up with this e-mail.
            var name = string.IsNullOrWhiteSpace(request.Name) ? email[..email.IndexOf('@')] : request.Name;
            user = User.CreateInvited(name, email);
            users.Add(user);
        }

        group.AddMember(user.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!user.EmailConfirmed && !user.IsDemo)
        {
            await InviteAsync(user, me, group, language, cancellationToken);
        }

        return await ToDtoAsync(group, cancellationToken);
    }

    /// <summary>
    /// E-mails the link to sign up. Best effort: the person is in the group either way, and can still
    /// sign up with this e-mail if the message never arrives.
    /// </summary>
    private async Task InviteAsync(User invited, User inviter, Group group, string? language, CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.SendAsync(
                AccountEmails.Invitation(invited, inviter.Name, group.Name, appLinks.SignUp(invited.Email), language),
                cancellationToken);
        }
        catch (EmailDeliveryException)
        {
        }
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
        var deleted = !group.HasMembers;
        if (deleted)
        {
            groups.Remove(group);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (deleted)
        {
            var receiptKeys = groupExpenses.Where(e => e.ReceiptKey is not null).Select(e => e.ReceiptKey!)
                .Concat(OwnFiles(group));
            await ReceiptService.DeleteAllQuietlyAsync(receipts, logger, receiptKeys, cancellationToken);
        }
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

    public async Task<InviteDto> GetInviteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        if (group.InviteCode is null)
        {
            group.ChangeInviteCode(NewInviteCode());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new InviteDto(group.InviteCode!);
    }

    public async Task<InviteDto> ResetInviteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await GetForOwnerAsync(groupId, currentUserId, cancellationToken);
        group.ChangeInviteCode(NewInviteCode());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new InviteDto(group.InviteCode!);
    }

    public async Task<InvitePreviewDto> PreviewInviteAsync(Guid currentUserId, string code, CancellationToken cancellationToken)
    {
        var group = await GetByInviteAsync(currentUserId, code, cancellationToken);
        return new InvitePreviewDto(group.Id, group.Name, group.Members.Count, group.IsMember(currentUserId));
    }

    public async Task<GroupDto> JoinAsync(Guid currentUserId, string code, CancellationToken cancellationToken)
    {
        var group = await GetByInviteAsync(currentUserId, code, cancellationToken);
        if (!group.IsMember(currentUserId))
        {
            group.AddMember(currentUserId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await ToDtoAsync(group, cancellationToken);
    }

    /// <summary>
    /// The group behind an invite code. Like adding by e-mail, demo copies are sealed off: a demo visitor
    /// can't join a real group and nobody can join a demo one, so those codes simply aren't found.
    /// </summary>
    private async Task<Group> GetByInviteAsync(Guid currentUserId, string code, CancellationToken cancellationToken)
    {
        var group = string.IsNullOrWhiteSpace(code) || code.Length != Group.InviteCodeLength
            ? null
            : await groups.GetByInviteCodeAsync(code, cancellationToken);
        if (group is null)
        {
            throw new NotFoundException("Invite", code);
        }

        var me = await users.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("User", currentUserId);
        var owner = await users.GetByIdAsync(group.OwnerUserId, cancellationToken);
        if (me.IsDemo || me.IsDeleted || owner?.IsDemo == true)
        {
            throw new NotFoundException("Invite", code);
        }

        return group;
    }

    /// <summary>22 random URL-safe characters (128 bits): impossible to guess.</summary>
    private static string NewInviteCode() =>
        Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static IEnumerable<string> OwnFiles(Group group) =>
        group.PhotoKey is null ? [] : [group.PhotoKey];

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
            group.Currency,
            PhotoService.PhotoIdOf(group.PhotoKey));
    }
}
