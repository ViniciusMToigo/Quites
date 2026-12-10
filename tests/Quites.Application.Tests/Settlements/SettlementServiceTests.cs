using FluentAssertions;
using FluentValidation;
using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Application.Settlements;
using Quites.Domain.Common;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Settlements;

public class SettlementServiceTests
{
    private readonly ISettlementRepository _settlements = Substitute.For<ISettlementRepository>();
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SettlementService _sut;
    private readonly Group _group;

    public SettlementServiceTests()
    {
        _group = GroupOf(Alice, Bob, Carol);
        _groups.GetByIdAsync(_group.Id, Ct).Returns(_group);
        _sut = new SettlementService(_settlements, _groups, _unitOfWork, new SettlementRequestValidator());
    }

    private Settlement StoredSettlement()
    {
        var settlement = Settlement.Create(_group, Bob.Id, Alice.Id, 30m, Today);
        _settlements.GetByIdAsync(settlement.Id, Ct).Returns(settlement);
        return settlement;
    }

    [Fact]
    public async Task CreateAsync_AsMember_RecordsThePaymentAndSaves()
    {
        var result = await _sut.CreateAsync(Carol.Id, _group.Id, new SettlementRequest(Bob.Id, Alice.Id, 30m, Today), Ct);

        result.Should().BeEquivalentTo(new { GroupId = _group.Id, FromUserId = Bob.Id, ToUserId = Alice.Id, Amount = 30m });
        _settlements.Received(1).Add(Arg.Is<Settlement>(s => s.Id == result.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task CreateAsync_AsNonMember_ThrowsNotFound()
    {
        var act = () => _sut.CreateAsync(Dave.Id, _group.Id, new SettlementRequest(Bob.Id, Alice.Id, 30m, Today), Ct);

        await act.Should().ThrowAsync<NotFoundException>();
        _settlements.DidNotReceive().Add(Arg.Any<Settlement>());
    }

    [Fact]
    public async Task CreateAsync_ToSomeoneOutsideTheGroup_ThrowsDomainException()
    {
        var act = () => _sut.CreateAsync(Bob.Id, _group.Id, new SettlementRequest(Bob.Id, Dave.Id, 30m, Today), Ct);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task CreateAsync_InvalidRequest_ThrowsValidation()
    {
        var act = () => _sut.CreateAsync(Bob.Id, _group.Id, new SettlementRequest(Bob.Id, Bob.Id, 0m, Today), Ct);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ListAsync_AsMember_ReturnsTheGroupsPayments()
    {
        var settlement = Settlement.Create(_group, Bob.Id, Alice.Id, 30m, Today);
        _settlements.GetByGroupAsync(_group.Id, Ct).Returns(new[] { settlement });

        var result = await _sut.ListAsync(Alice.Id, _group.Id, Ct);

        result.Should().ContainSingle().Which.Id.Should().Be(settlement.Id);
    }

    [Fact]
    public async Task DeleteAsync_AsMember_RemovesAndSaves()
    {
        var settlement = StoredSettlement();

        await _sut.DeleteAsync(Carol.Id, settlement.Id, Ct);

        _settlements.Received(1).Remove(settlement);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task DeleteAsync_AsNonMember_ThrowsNotFound()
    {
        var settlement = StoredSettlement();

        var act = () => _sut.DeleteAsync(Dave.Id, settlement.Id, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
        _settlements.DidNotReceive().Remove(Arg.Any<Settlement>());
    }
}
