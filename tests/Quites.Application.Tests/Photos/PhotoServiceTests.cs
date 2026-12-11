using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;
using Quites.Application.Photos;
using Quites.Domain.Common;
using Quites.Domain.Groups;
using Quites.Domain.Users;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Photos;

public class PhotoServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly PhotoService _sut;
    private readonly User _paula = User.Create("Paula", "paula@example.com", "hash");

    public PhotoServiceTests()
    {
        _users.ResolvesKnownUsers();
        _users.GetByIdAsync(_paula.Id, Arg.Any<CancellationToken>()).Returns(_paula);
        _storage.IsAvailable.Returns(true);
        _groups.GetForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Group>());
        _sut = new PhotoService(_users, _groups, _unitOfWork, _storage, NullLogger<PhotoService>.Instance);
    }

    private static MemoryStream Bytes() => new([1, 2, 3]);

    [Fact]
    public async Task SetMyPhotoAsync_StoresItAndReturnsItsId()
    {
        var result = await _sut.SetMyPhotoAsync(_paula.Id, Bytes(), "image/jpeg", 3, Ct);

        _paula.PhotoKey.Should().StartWith($"photos/users/{_paula.Id:N}/").And.EndWith(".jpg");
        result.PhotoId.Should().Be(PhotoService.PhotoIdOf(_paula.PhotoKey)).And.NotBeNull();
        await _storage.Received(1).SaveAsync(_paula.PhotoKey!, Arg.Any<Stream>(), "image/jpeg", Ct);
    }

    [Fact]
    public async Task SetMyPhotoAsync_ReplacingIt_DeletesTheOldFile()
    {
        _paula.ChangePhoto("photos/users/old.jpg");

        await _sut.SetMyPhotoAsync(_paula.Id, Bytes(), "image/png", 3, Ct);

        await _storage.Received(1).DeleteAsync("photos/users/old.jpg", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("application/pdf", 3)]
    [InlineData("image/jpeg", PhotoService.MaxBytes + 1)]
    public async Task SetMyPhotoAsync_RejectsOtherFiles(string contentType, long length)
    {
        var act = () => _sut.SetMyPhotoAsync(_paula.Id, Bytes(), contentType, length, Ct);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task SetMyPhotoAsync_InTheDemo_IsForbidden()
    {
        var demo = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _users.GetByIdAsync(demo.Id, Arg.Any<CancellationToken>()).Returns(demo);

        var act = () => _sut.SetMyPhotoAsync(demo.Id, Bytes(), "image/jpeg", 3, Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GetUserPhotoAsync_OnlyForPeopleInASharedGroup()
    {
        _paula.ChangePhoto("photos/users/p/1.webp");
        var content = new MemoryStream([9]);
        _storage.OpenAsync("photos/users/p/1.webp", Arg.Any<CancellationToken>()).Returns(content);
        var group = GroupOf(Alice);
        group.AddMember(_paula.Id);
        _groups.GetForUserAsync(Alice.Id, Arg.Any<CancellationToken>()).Returns([group]);

        var photo = await _sut.GetUserPhotoAsync(Alice.Id, _paula.Id, Ct);
        var stranger = () => _sut.GetUserPhotoAsync(Bob.Id, _paula.Id, Ct);

        photo.Should().Be(new PhotoFile(content, "image/webp"));
        await stranger.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task SetGroupPhotoAsync_IsForTheManagerOnly()
    {
        var group = GroupOf(Alice, Bob);
        _groups.GetByIdAsync(group.Id, Ct).Returns(group);

        var byMember = () => _sut.SetGroupPhotoAsync(Bob.Id, group.Id, Bytes(), "image/jpeg", 3, Ct);
        await byMember.Should().ThrowAsync<ForbiddenException>();

        await _sut.SetGroupPhotoAsync(Alice.Id, group.Id, Bytes(), "image/jpeg", 3, Ct);
        group.PhotoKey.Should().StartWith($"photos/groups/{group.Id:N}/");

        await _sut.RemoveGroupPhotoAsync(Alice.Id, group.Id, Ct);
        group.PhotoKey.Should().BeNull();
    }
}
