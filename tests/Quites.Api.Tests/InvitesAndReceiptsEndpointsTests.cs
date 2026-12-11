using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Quites.Application.Expenses;
using Quites.Application.Groups;
using Quites.Application.Users;

namespace Quites.Api.Tests;

[Collection(QuitesApiCollection.Name)]
public class InvitesAndReceiptsEndpointsTests(QuitesApiFactory factory)
{
    [Fact]
    public async Task InviteLink_LetsSomeoneJoin_UntilTheManagerReplacesIt()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var carol = await factory.CreateUserAsync("Carol");
        var group = await alice.CreateGroupAsync("Trip");

        var invite = (await alice.Client.GetFromJsonAsync<InviteDto>($"/api/groups/{group.Id}/invite"))!;
        var preview = (await bob.Client.GetFromJsonAsync<InvitePreviewDto>($"/api/invites/{invite.Code}"))!;
        var joined = await bob.Client.PostAsync($"/api/invites/{invite.Code}/join", null);

        preview.Should().Be(new InvitePreviewDto(group.Id, "Trip", 1, false));
        joined.StatusCode.Should().Be(HttpStatusCode.OK);
        (await joined.Content.ReadFromJsonAsync<GroupDto>())!.Members.Should().Contain(m => m.Id == bob.Id);

        (await bob.Client.PostAsync($"/api/groups/{group.Id}/invite", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden, "only the manager replaces the link");
        (await alice.Client.PostAsync($"/api/groups/{group.Id}/invite", null)).EnsureSuccessStatusCode();
        (await carol.Client.PostAsync($"/api/invites/{invite.Code}/join", null))
            .StatusCode.Should().Be(HttpStatusCode.NotFound, "the old link stopped working");
    }

    [Fact]
    public async Task Receipt_CanBeAttachedDownloadedAndRemoved()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var outsider = await factory.CreateUserAsync("Eve");
        var group = await alice.CreateGroupAsync("Trip", bob);
        var expense = await alice.CreateExpenseAsync(group.Id, "Dinner", 90m, alice.Id);
        var url = $"/api/expenses/{expense.Id}/receipt";
        byte[] photo = [0xFF, 0xD8, 0xFF, 1, 2, 3];

        var attached = await bob.Client.PutAsync(url, Upload(photo, "image/jpeg"));
        attached.StatusCode.Should().Be(HttpStatusCode.OK);
        (await attached.Content.ReadFromJsonAsync<ExpenseDto>())!.ReceiptContentType.Should().Be("image/jpeg");

        var download = await alice.Client.GetAsync(url);
        download.Content.Headers.ContentType!.MediaType.Should().Be("image/jpeg");
        (await download.Content.ReadAsByteArrayAsync()).Should().Equal(photo);
        (await outsider.Client.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await alice.Client.PutAsync(url, Upload([1], "text/html"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await alice.Client.DeleteAsync(url)).EnsureSuccessStatusCode();
        (await alice.Client.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        Directory.EnumerateFiles(factory.ReceiptsPath, "*", SearchOption.AllDirectories)
            .Should().NotContain(f => f.Contains(expense.Id.ToString("N")));
    }

    [Fact]
    public async Task Photos_AreSeenByGroupMatesOnly()
    {
        var alice = await factory.CreateUserAsync("Alice");
        var bob = await factory.CreateUserAsync("Bob");
        var outsider = await factory.CreateUserAsync("Eve");
        var group = await alice.CreateGroupAsync("Trip", bob);
        byte[] photo = [0x89, 0x50, 0x4E, 0x47];

        var me = await bob.Client.PutAsync("/api/me/photo", Upload(photo, "image/png"));
        (await me.Content.ReadFromJsonAsync<UserDto>())!.PhotoId.Should().NotBeNull();
        (await alice.Client.GetByteArrayAsync($"/api/users/{bob.Id}/photo")).Should().Equal(photo);
        (await outsider.Client.GetAsync($"/api/users/{bob.Id}/photo")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await bob.Client.PutAsync($"/api/groups/{group.Id}/photo", Upload(photo, "image/png")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden, "only the manager sets the cover");
        (await alice.Client.PutAsync($"/api/groups/{group.Id}/photo", Upload(photo, "image/png")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await bob.Client.GetFromJsonAsync<GroupDto>($"/api/groups/{group.Id}"))!.PhotoId.Should().NotBeNull();
        (await bob.Client.GetByteArrayAsync($"/api/groups/{group.Id}/photo")).Should().Equal(photo);
    }

    private static MultipartFormDataContent Upload(byte[] bytes, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", "receipt" } };
    }
}
