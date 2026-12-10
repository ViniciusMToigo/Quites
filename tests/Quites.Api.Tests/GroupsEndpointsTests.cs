using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Quites.Application.Groups;

namespace Quites.Api.Tests;

[Collection(QuitesApiCollection.Name)]
public class GroupsEndpointsTests(QuitesApiFactory factory)
{
    [Fact]
    public async Task ListGroups_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/groups");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateGroup_Returns201WithLocationAndTheCreatorAsMember()
    {
        var alice = await factory.CreateUserAsync("Alice");

        var response = await alice.Client.PostAsJsonAsync("/api/groups", new CreateGroupRequest("Trip to Floripa", "BRL"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var group = await response.Content.ReadFromJsonAsync<GroupDto>();
        response.Headers.Location!.ToString().Should().EndWith($"/api/groups/{group!.Id}");
        group.Name.Should().Be("Trip to Floripa");
        group.OwnerUserId.Should().Be(alice.Id);
        group.Members.Should().ContainSingle().Which.Id.Should().Be(alice.Id);
    }

    [Fact]
    public async Task CreateGroup_WithBlankName_Returns400WithNameError()
    {
        var alice = await factory.CreateUserAsync("Alice");

        var response = await alice.Client.PostAsJsonAsync("/api/groups", new CreateGroupRequest("", "BRL"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Should().ContainKey("name");
    }

    [Fact]
    public async Task ListGroups_ReturnsOnlyTheGroupsTheUserBelongsTo()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var shared = await alice.CreateGroupAsync("Shared", bob);
        var bobsOwn = await bob.CreateGroupAsync("Bob only");

        var groups = (await alice.Client.GetFromJsonAsync<List<GroupSummaryDto>>("/api/groups"))!;

        groups.Select(g => g.Id).Should().Contain(shared.Id).And.NotContain(bobsOwn.Id);
        groups.Single(g => g.Id == shared.Id).MemberCount.Should().Be(2);
    }

    [Fact]
    public async Task GetGroup_AsNonMember_Returns404()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var outsider = await factory.CreateUserAsync("Outsider");
        var group = await alice.CreateGroupAsync("Private");

        var response = await outsider.Client.GetAsync($"/api/groups/{group.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddMember_ByEmail_LetsTheNewMemberSeeTheGroup()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("House");

        var added = await alice.Client.PostAsJsonAsync($"/api/groups/{group.Id}/members", new AddMemberRequest(bob.Email));
        var seenByBob = await bob.Client.GetAsync($"/api/groups/{group.Id}");

        added.StatusCode.Should().Be(HttpStatusCode.OK);
        seenByBob.StatusCode.Should().Be(HttpStatusCode.OK);
        (await seenByBob.Content.ReadFromJsonAsync<GroupDto>())!.Members.Select(m => m.Id)
            .Should().BeEquivalentTo(new[] { alice.Id, bob.Id });
    }

    [Fact]
    public async Task AddMember_WithAnEmailWithoutAccount_InvitesThemAsNotConfirmed()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var group = await alice.CreateGroupAsync("House");
        var email = $"ghost-{Guid.NewGuid():N}@test.dev";

        var response = await alice.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/members", new AddMemberRequest(email, "Gaspar"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var invited = (await response.Content.ReadFromJsonAsync<GroupDto>())!.Members.Single(m => m.Email == email);
        invited.Name.Should().Be("Gaspar");
        invited.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateGroup_AsCreator_RenamesIt()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var group = await alice.CreateGroupAsync("House");

        var response = await alice.Client.PutAsJsonAsync($"/api/groups/{group.Id}", new UpdateGroupRequest("Beach house", "BRL"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GroupDto>())!.Name.Should().Be("Beach house");
    }

    [Fact]
    public async Task DeleteGroup_AsMemberWhoIsNotTheCreator_Returns403()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("House", bob);

        var response = await bob.Client.DeleteAsync($"/api/groups/{group.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteGroup_AsCreator_Returns204AndTheGroupIsGone()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var group = await alice.CreateGroupAsync("Temporary");

        var deleted = await alice.Client.DeleteAsync($"/api/groups/{group.Id}");
        var afterwards = await alice.Client.GetAsync($"/api/groups/{group.Id}");

        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        afterwards.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateGroup_InAnotherCurrency_ReturnsItEverywhere()
    {
        var alice = await factory.CreateUserAsync("Alice");

        var group = await alice.CreateGroupAsync("Trip to Tokyo", "JPY");

        group.Currency.Should().Be("JPY");
        var mine = await alice.Client.GetFromJsonAsync<List<GroupSummaryDto>>("/api/groups");
        mine!.Single(g => g.Id == group.Id).Currency.Should().Be("JPY");
    }

    [Fact]
    public async Task UpdateGroup_CurrencyAfterTheFirstExpense_Returns409()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var group = await alice.CreateGroupAsync("House");
        await alice.CreateExpenseAsync(group.Id, "Internet", 100m, alice.User.Id);

        var response = await alice.Client.PutAsJsonAsync($"/api/groups/{group.Id}", new UpdateGroupRequest("House", "USD"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GroupWithoutCurrency_RejectsExpensesUntilOneIsChosen()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var created = await alice.Client.PostAsJsonAsync("/api/groups", new { name = "House" });
        var group = (await created.Content.ReadFromJsonAsync<GroupDto>())!;
        group.Currency.Should().BeNull();
        var expense = new Quites.Application.Expenses.ExpenseRequest("Rent", 100m, ApiTestHelpers.Today, alice.User.Id);

        var rejected = await alice.Client.PostAsJsonAsync($"/api/groups/{group.Id}/expenses", expense);
        await alice.Client.PutAsJsonAsync($"/api/groups/{group.Id}", new UpdateGroupRequest("House", "EUR"));
        var accepted = await alice.Client.PostAsJsonAsync($"/api/groups/{group.Id}/expenses", expense);

        rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        accepted.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task LeaveGroup_WithZeroBalance_Returns204AndTheGroupIsGone()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("Trip", bob);

        var response = await bob.Client.DeleteAsync($"/api/groups/{group.Id}/members/{bob.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await bob.Client.GetAsync($"/api/groups/{group.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var left = (await alice.Client.GetFromJsonAsync<GroupDto>($"/api/groups/{group.Id}"))!;
        left.Members.Select(m => m.Id).Should().Equal(alice.Id);
    }

    [Fact]
    public async Task LeaveGroup_WhileOwingMoney_Returns409()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("Trip", bob);
        await alice.CreateExpenseAsync(group.Id, "Dinner", 90m, alice.Id);

        var response = await bob.Client.DeleteAsync($"/api/groups/{group.Id}/members/{bob.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RemoveMember_ByAnotherMember_Returns403_ByTheManager_Returns204()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var carol = await factory.CreateUserAsync("Carol");
        var group = await alice.CreateGroupAsync("Trip", bob, carol);

        (await bob.Client.DeleteAsync($"/api/groups/{group.Id}/members/{carol.Id}"))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await alice.Client.DeleteAsync($"/api/groups/{group.Id}/members/{carol.Id}"))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task TransferOwnership_ThenTheNewManagerCanRenameAndTheOldOneCant()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("Trip", bob);

        var response = await alice.Client.PutAsJsonAsync($"/api/groups/{group.Id}/owner", new TransferOwnershipRequest(bob.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GroupDto>())!.OwnerUserId.Should().Be(bob.Id);
        (await alice.Client.PutAsJsonAsync($"/api/groups/{group.Id}", new UpdateGroupRequest("Beach")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await bob.Client.PutAsJsonAsync($"/api/groups/{group.Id}", new UpdateGroupRequest("Beach")))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ManagerLeaves_TheMemberWhoJoinedFirstTakesOver()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var carol = await factory.CreateUserAsync("Carol");
        var group = await alice.CreateGroupAsync("Trip", carol, bob);

        (await alice.Client.DeleteAsync($"/api/groups/{group.Id}/members/{alice.Id}"))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var after = (await bob.Client.GetFromJsonAsync<GroupDto>($"/api/groups/{group.Id}"))!;
        after.OwnerUserId.Should().Be(carol.Id);
    }
}
