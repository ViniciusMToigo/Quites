using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Quites.Application.Balances;
using Quites.Application.Settlements;

namespace Quites.Api.Tests;

[Collection(QuitesApiCollection.Name)]
public class SettlementsEndpointsTests(QuitesApiFactory factory)
{
    [Fact]
    public async Task RecordingThePayment_SettlesTheBalances_AndDeletingItUndoesThat()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("House", bob);
        await alice.CreateExpenseAsync(group.Id, "Groceries", 100m, alice.User.Id); // Bob owes 50

        var created = await bob.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/settlements", new SettlementRequest(bob.User.Id, alice.User.Id, 50m, ApiTestHelpers.Today));

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var settlement = (await created.Content.ReadFromJsonAsync<SettlementDto>())!;
        created.Headers.Location!.ToString().Should().EndWith($"/api/settlements/{settlement.Id}");

        var settled = await alice.Client.GetFromJsonAsync<GroupBalancesDto>($"/api/groups/{group.Id}/balances");
        settled!.Balances.Should().OnlyContain(b => b.Amount == 0m);
        settled.SuggestedTransfers.Should().BeEmpty();

        var list = await alice.Client.GetFromJsonAsync<List<SettlementDto>>($"/api/groups/{group.Id}/settlements");
        list.Should().ContainSingle().Which.Id.Should().Be(settlement.Id);

        (await alice.Client.DeleteAsync($"/api/settlements/{settlement.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var again = await alice.Client.GetFromJsonAsync<GroupBalancesDto>($"/api/groups/{group.Id}/balances");
        again!.SuggestedTransfers.Should().ContainSingle().Which.Amount.Should().Be(50m);
    }

    [Fact]
    public async Task RecordPayment_AsOutsider_Returns404()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var mallory = await factory.CreateUserAsync("Mallory");
        var group = await alice.CreateGroupAsync("House", bob);

        var response = await mallory.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/settlements", new SettlementRequest(bob.User.Id, alice.User.Id, 50m, ApiTestHelpers.Today));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RecordPayment_ToYourself_Returns400()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var group = await alice.CreateGroupAsync("House");

        var response = await alice.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/settlements", new SettlementRequest(alice.User.Id, alice.User.Id, 50m, ApiTestHelpers.Today));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RecordPayment_FromSomeoneWhoOwesNothing_Returns409()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("House", bob);

        var response = await alice.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/settlements", new SettlementRequest(bob.User.Id, alice.User.Id, 10m, ApiTestHelpers.Today));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RecordPayment_MoreThanWhatIsOwed_Returns409()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var group = await alice.CreateGroupAsync("House", bob);
        await alice.CreateExpenseAsync(group.Id, "Groceries", 100m, alice.User.Id); // Bob owes 50

        var response = await bob.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/settlements", new SettlementRequest(bob.User.Id, alice.User.Id, 60m, ApiTestHelpers.Today));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
