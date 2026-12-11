using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Quites.Application.Auth;
using Quites.Application.Users;

namespace Quites.Auth.Api.Tests;

[Collection(AuthApiCollection.Name)]
public class AuthEndpointsTests(AuthApiFactory factory)
{
    private const string Password = "Passw0rd!";

    private readonly HttpClient _client = factory.CreateClient();

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@test.dev";

    /// <summary>Signs up and confirms the e-mail with the code it received, which logs the user in.</summary>
    private async Task<AuthResponse> RegisterAsync(string email)
    {
        (await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, Password)))
            .EnsureSuccessStatusCode();
        var verified = await _client.PostAsJsonAsync(
            "/api/auth/verify-email", new VerifyEmailRequest(email, factory.Emails.LastCodeFor(email)));
        verified.EnsureSuccessStatusCode();
        return (await verified.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    [Fact]
    public async Task Health_IsPublic_Returns200()
    {
        var response = await _client.GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_WithValidData_Returns202AndEmailsACode_NotAToken()
    {
        var email = UniqueEmail();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(new RegisterRequest("Alice", email, Password)),
        };
        request.Headers.AcceptLanguage.ParseAdd("pt-BR");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadFromJsonAsync<RegistrationResponse>())!.Email.Should().Be(email);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("accessToken");
        var sent = factory.Emails.SentTo(email).Should().ContainSingle().Subject;
        sent.Subject.Should().StartWith("Seu código do Quites");
    }

    [Fact]
    public async Task Login_BeforeConfirming_Returns403EmailNotConfirmed_ThenTheCodeLogsIn()
    {
        var email = UniqueEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, Password));

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        login.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await login.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.Should().Be("Email not confirmed");

        var verified = await _client.PostAsJsonAsync(
            "/api/auth/verify-email", new VerifyEmailRequest(email, factory.Emails.LastCodeFor(email)));
        verified.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password)))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task VerifyEmail_WithAWrongCode_Returns400()
    {
        var email = UniqueEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, Password));
        var wrong = factory.Emails.LastCodeFor(email) == "000000" ? "111111" : "000000";

        var response = await _client.PostAsJsonAsync("/api/auth/verify-email", new VerifyEmailRequest(email, wrong));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.Should().Be("Invalid code");
    }

    [Fact]
    public async Task ForgotPassword_ThenReset_SetsTheNewPassword()
    {
        var email = UniqueEmail();
        await RegisterAsync(email);

        (await _client.PostAsJsonAsync("/api/auth/forgot-password", new EmailRequest(email)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var reset = await _client.PostAsJsonAsync(
            "/api/auth/reset-password", new ResetPasswordRequest(email, factory.Emails.LastCodeFor(email), "N3wPassword"));

        reset.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "N3wPassword")))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ForgotPassword_ForAnUnknownEmail_Returns204AndSendsNothing()
    {
        var email = UniqueEmail();

        var response = await _client.PostAsJsonAsync("/api/auth/forgot-password", new EmailRequest(email));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        factory.Emails.SentTo(email).Should().BeEmpty();
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409Problem()
    {
        var email = UniqueEmail();
        await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Bob", email, Password));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400WithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", UniqueEmail(), "weak"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("password");
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithToken()
    {
        var email = UniqueEmail();
        await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401Problem()
    {
        var email = UniqueEmail();
        await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassw0rd"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Detail.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithTamperedToken_Returns401()
    {
        var auth = await RegisterAsync(UniqueEmail());
        var tampered = auth.AccessToken[..^4] + "AAAA";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsTheCurrentUser()
    {
        var email = UniqueEmail();
        var auth = await RegisterAsync(email);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var me = await response.Content.ReadFromJsonAsync<UserDto>();
        me!.Id.Should().Be(auth.User.Id);
        me.Email.Should().Be(email);
    }

    [Fact]
    public async Task Demo_LogsInToAPrivateCopy_AndLoggingOutDeletesIt()
    {
        var started = await _client.PostAsync("/api/auth/demo", null);
        started.StatusCode.Should().Be(HttpStatusCode.OK);
        var session = (await started.Content.ReadFromJsonAsync<AuthResponse>())!;
        session.User.IsDemo.Should().BeTrue();
        session.User.Name.Should().Be("Alice");

        var demoClient = factory.CreateClient();
        demoClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        (await demoClient.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await demoClient.DeleteAsync("/api/auth/demo")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await demoClient.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Demo_TwoVisitorsGetDifferentCopies()
    {
        var first = (await (await _client.PostAsync("/api/auth/demo", null)).Content.ReadFromJsonAsync<AuthResponse>())!;
        var second = (await (await _client.PostAsync("/api/auth/demo", null)).Content.ReadFromJsonAsync<AuthResponse>())!;

        second.User.Id.Should().NotBe(first.User.Id);
        second.User.Email.Should().NotBe(first.User.Email);
    }

    [Fact]
    public async Task UpdateMe_And_ChangePassword_WorkWithTheToken()
    {
        var email = UniqueEmail();
        var auth = await RegisterAsync(email);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var renamed = await client.PutAsJsonAsync("/api/auth/me", new UpdateProfileRequest("Alice Smith"));
        renamed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await renamed.Content.ReadFromJsonAsync<UserDto>())!.Name.Should().Be("Alice Smith");

        var wrong = await client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest("Wrong1234", "N3wPassword"));
        wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await wrong.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Should().ContainKey("currentPassword");

        (await client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest(Password, "N3wPassword")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "N3wPassword")))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PixKey_IsSavedAndReturnedOnlyToTheUser()
    {
        var auth = await RegisterAsync(UniqueEmail());
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        (await client.PutAsJsonAsync("/api/auth/me/pix-key", new UpdatePixKeyRequest("123")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var saved = await client.PutAsJsonAsync("/api/auth/me/pix-key", new UpdatePixKeyRequest("+5511987654321"));
        saved.StatusCode.Should().Be(HttpStatusCode.OK);
        (await saved.Content.ReadFromJsonAsync<UserDto>())!.PixKey.Should().Be("+5511987654321");
        (await client.GetFromJsonAsync<UserDto>("/api/auth/me"))!.PixKey.Should().Be("+5511987654321");
    }

    [Fact]
    public async Task DeleteAccount_NeedsThePasswordAndFreesTheEmail()
    {
        var email = UniqueEmail();
        var auth = await RegisterAsync(email);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var wrong = await client.PostAsJsonAsync("/api/auth/delete-account", new DeleteAccountRequest("Wrong1234"));
        wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await wrong.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Should().ContainKey("password");

        (await client.PostAsJsonAsync("/api/auth/delete-account", new DeleteAccountRequest(Password)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        // The e-mail is free again: signing up with it starts a brand-new account.
        (await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, Password)))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Refresh_TradesTheTokenOnce_AndLogoutEndsTheSession()
    {
        var auth = await RegisterAsync(UniqueEmail());

        var refreshed = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var session = (await refreshed.Content.ReadFromJsonAsync<AuthResponse>())!;
        session.AccessToken.Should().NotBeNullOrEmpty();

        (await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized, "each refresh token works once");

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(session.User.Email, Password));
        var fresh = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        (await _client.PostAsJsonAsync("/api/auth/logout", new RefreshRequest(fresh.RefreshToken)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(fresh.RefreshToken)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
