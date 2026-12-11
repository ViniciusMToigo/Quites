using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;
using Quites.Application.Expenses;
using Quites.Domain.Common;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Users;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Expenses;

public class ReceiptServiceTests
{
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ReceiptService _sut;
    private readonly Group _group;
    private readonly Expense _dinner;

    public ReceiptServiceTests()
    {
        _users.ResolvesKnownUsers();
        _storage.IsAvailable.Returns(true);
        _group = GroupOf(Alice, Bob);
        _groups.GetByIdAsync(_group.Id, Ct).Returns(_group);
        _dinner = Expense.Create(_group, "Dinner", 90m, Today, Alice.Id);
        _expenses.GetByIdAsync(_dinner.Id, Ct).Returns(_dinner);
        _sut = new ReceiptService(_expenses, _groups, _users, _unitOfWork, _storage, NullLogger<ReceiptService>.Instance);
    }

    private Task<ExpenseDto> Attach(Guid userId, string contentType = "image/jpeg", long length = 1000) =>
        _sut.AttachAsync(userId, _dinner.Id, new MemoryStream([1, 2, 3]), contentType, length, Ct);

    [Fact]
    public async Task AttachAsync_StoresTheFileUnderTheGroupAndExpense()
    {
        var result = await Attach(Bob.Id);

        result.ReceiptContentType.Should().Be("image/jpeg");
        _dinner.ReceiptKey.Should().StartWith($"receipts/{_group.Id:N}/{_dinner.Id:N}/").And.EndWith(".jpg");
        await _storage.Received(1).SaveAsync(_dinner.ReceiptKey!, Arg.Any<Stream>(), "image/jpeg", Ct);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task AttachAsync_ReplacingAReceipt_DeletesTheOldFile()
    {
        _dinner.AttachReceipt("receipts/old.jpg", "image/jpeg");

        await Attach(Bob.Id, "application/pdf");

        _dinner.ReceiptKey.Should().EndWith(".pdf");
        await _storage.Received(1).DeleteAsync("receipts/old.jpg", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("text/html", 1000)]
    [InlineData("image/jpeg", ReceiptService.MaxBytes + 1)]
    [InlineData("image/jpeg", 0)]
    public async Task AttachAsync_RejectsOtherTypesAndSizes(string contentType, long length)
    {
        var act = () => Attach(Bob.Id, contentType, length);

        await act.Should().ThrowAsync<DomainException>();
        await _storage.DidNotReceive().SaveAsync(
            Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AttachAsync_AsNonMember_ThrowsNotFound()
    {
        var act = () => Attach(Carol.Id);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task AttachAsync_InTheDemo_IsForbidden()
    {
        var demo = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _users.GetByIdAsync(demo.Id, Arg.Any<CancellationToken>()).Returns(demo);
        _group.AddMember(demo.Id);

        var act = () => Attach(demo.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task AttachAsync_WithoutStorage_IsUnavailable()
    {
        _storage.IsAvailable.Returns(false);

        var act = () => Attach(Bob.Id);

        await act.Should().ThrowAsync<StorageUnavailableException>();
    }

    [Fact]
    public async Task GetAsync_ReturnsTheFile()
    {
        _dinner.AttachReceipt("receipts/a.pdf", "application/pdf");
        var content = new MemoryStream([1]);
        _storage.OpenAsync("receipts/a.pdf", Ct).Returns(content);

        var receipt = await _sut.GetAsync(Bob.Id, _dinner.Id, Ct);

        receipt.Should().Be(new ReceiptFile(content, "application/pdf"));
    }

    [Fact]
    public async Task GetAsync_WithoutAReceipt_ThrowsNotFound()
    {
        var act = () => _sut.GetAsync(Bob.Id, _dinner.Id, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task RemoveAsync_DetachesAndDeletesTheFile()
    {
        _dinner.AttachReceipt("receipts/a.jpg", "image/jpeg");

        var result = await _sut.RemoveAsync(Bob.Id, _dinner.Id, Ct);

        result.ReceiptContentType.Should().BeNull();
        _dinner.HasReceipt.Should().BeFalse();
        await _storage.Received(1).DeleteAsync("receipts/a.jpg", Arg.Any<CancellationToken>());
    }
}
