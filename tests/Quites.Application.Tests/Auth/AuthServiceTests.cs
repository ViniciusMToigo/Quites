using System.Text.RegularExpressions;
using FluentAssertions;
using FluentValidation;
using NSubstitute;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Email;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Security;
using Quites.Application.Auth;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Users;

namespace Quites.Application.Tests.Auth;

public class AuthServiceTests
{
    private static readonly AccessToken Token = new("jwt-token", new DateTimeOffset(2026, 11, 5, 12, 0, 0, TimeSpan.Zero));
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IDemoSandbox _demo = Substitute.For<IDemoSandbox>();
    private readonly InMemoryCodes _codes = new();
    private readonly InMemoryRefreshTokens _refreshTokens = new();
    private readonly CapturingEmailSender _emails = new();
    private readonly ManualClock _clock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        // Fake hasher: "secret" becomes "hashed:secret", which keeps assertions readable.
        _hasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.ArgAt<string>(0)}");
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => call.ArgAt<string>(1) == $"hashed:{call.ArgAt<string>(0)}");
        _tokens.CreateToken(Arg.Any<User>()).Returns(Token);

        _sut = new AuthService(
            _users, _unitOfWork, _hasher, _tokens, _demo,
            new EmailCodes(_codes, _unitOfWork, _emails, _clock),
            new RefreshTokens(_refreshTokens, _unitOfWork, _clock),
            new RegisterRequestValidator(), new LoginRequestValidator(), new VerifyEmailRequestValidator(),
            new EmailRequestValidator(), new ResetPasswordRequestValidator(), new UpdateProfileRequestValidator(),
            new ChangePasswordRequestValidator(), new UpdatePixKeyRequestValidator());
    }

    private User StoredAlice(bool confirmed)
    {
        var alice = User.Create("Alice", "alice@example.com", "hashed:Passw0rd!");
        if (confirmed)
        {
            alice.ConfirmEmail();
        }

        _users.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(alice);
        return alice;
    }

    private User ConfirmedAlice() => StoredAlice(confirmed: true);

    /// <summary>The 6-digit code of the last e-mail sent.</summary>
    private string LastCode() => Regex.Match(_emails.Sent[^1].TextBody, @"\b\d{6}\b").Value;

    [Fact]
    public async Task RegisterAsync_WithNewEmail_SavesAnUnconfirmedUserAndEmailsACode()
    {
        var response = await _sut.RegisterAsync(new RegisterRequest("Alice", " Alice@Example.com ", "Passw0rd!"), "pt-BR", Ct);

        response.Email.Should().Be("alice@example.com");
        _users.Received(1).Add(Arg.Is<User>(u =>
            u.Email == "alice@example.com" && u.PasswordHash == "hashed:Passw0rd!" && !u.EmailConfirmed));
        var email = _emails.Sent.Should().ContainSingle().Subject;
        email.ToEmail.Should().Be("alice@example.com");
        email.Subject.Should().StartWith("Seu código do Quites");
        LastCode().Should().MatchRegex(@"^\d{6}$");
        _codes.All.Should().ContainSingle().Which.CodeHash.Should().NotContain(LastCode());
    }

    [Fact]
    public async Task RegisterAsync_WithAConfirmedEmail_ThrowsConflictAndSendsNothing()
    {
        ConfirmedAlice();

        var act = () => _sut.RegisterAsync(new RegisterRequest("Alice", "alice@example.com", "Passw0rd!"), null, Ct);

        await act.Should().ThrowAsync<ConflictException>();
        _users.DidNotReceive().Add(Arg.Any<User>());
        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_AgainBeforeConfirming_StartsOverWithTheNewDetails()
    {
        var alice = StoredAlice(confirmed: false);

        await _sut.RegisterAsync(new RegisterRequest("Alice Smith", "alice@example.com", "N3wPassword"), null, Ct);

        alice.Name.Should().Be("Alice Smith");
        alice.PasswordHash.Should().Be("hashed:N3wPassword");
        _users.DidNotReceive().Add(Arg.Any<User>());
        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task RegisterAsync_SomeoneInvitedToAGroup_TakesOverTheInvitedAccount()
    {
        var invited = User.CreateInvited("alice", "alice@example.com");
        _users.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(invited);

        await _sut.RegisterAsync(new RegisterRequest("Alice Smith", "alice@example.com", "Passw0rd!"), null, Ct);

        invited.Name.Should().Be("Alice Smith");
        invited.IsInvited.Should().BeFalse();
        _users.DidNotReceive().Add(Arg.Any<User>());
        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task LoginAsync_AsSomeoneOnlyInvited_FailsLikeAWrongPassword()
    {
        var invited = User.CreateInvited("alice", "alice@example.com");
        _users.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(invited);
        _hasher.Verify(Arg.Any<string>(), "").Returns(false);

        var act = () => _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);

        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidRequest_ThrowsValidationBeforeTouchingTheDatabase()
    {
        var act = () => _sut.RegisterAsync(new RegisterRequest("Alice", "alice@example.com", "weak"), null, Ct);

        await act.Should().ThrowAsync<ValidationException>();
        await _users.DidNotReceive().GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VerifyEmailAsync_WithTheRightCode_ConfirmsAndLogsIn()
    {
        var alice = StoredAlice(confirmed: false);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);

        var response = await _sut.VerifyEmailAsync(new VerifyEmailRequest("alice@example.com", LastCode()), Ct);

        alice.EmailConfirmed.Should().BeTrue();
        response.AccessToken.Should().Be(Token.Token);
        _codes.All.Should().BeEmpty();
    }

    [Fact]
    public async Task VerifyEmailAsync_WithAWrongCode_CountsTheAttemptAndThrows()
    {
        var alice = StoredAlice(confirmed: false);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        var wrong = LastCode() == "000000" ? "111111" : "000000";

        var act = () => _sut.VerifyEmailAsync(new VerifyEmailRequest("alice@example.com", wrong), Ct);

        await act.Should().ThrowAsync<InvalidCodeException>();
        _codes.All.Single().FailedAttempts.Should().Be(1);
        alice.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task VerifyEmailAsync_AfterTooManyWrongCodes_EvenTheRightOneFails()
    {
        StoredAlice(confirmed: false);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        var right = LastCode();
        var wrong = right == "000000" ? "111111" : "000000";
        for (var i = 0; i < OneTimeCode.MaxAttempts; i++)
        {
            await FluentActions.Awaiting(() => _sut.VerifyEmailAsync(new VerifyEmailRequest("alice@example.com", wrong), Ct))
                .Should().ThrowAsync<InvalidCodeException>();
        }

        var act = () => _sut.VerifyEmailAsync(new VerifyEmailRequest("alice@example.com", right), Ct);

        await act.Should().ThrowAsync<InvalidCodeException>();
    }

    [Fact]
    public async Task VerifyEmailAsync_WithAnExpiredCode_Throws()
    {
        StoredAlice(confirmed: false);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        _clock.Advance(EmailCodes.Lifetime);

        var act = () => _sut.VerifyEmailAsync(new VerifyEmailRequest("alice@example.com", LastCode()), Ct);

        await act.Should().ThrowAsync<InvalidCodeException>();
    }

    [Fact]
    public async Task VerifyEmailAsync_ForAnUnknownEmail_ThrowsTheSameError()
    {
        var act = () => _sut.VerifyEmailAsync(new VerifyEmailRequest("nobody@example.com", "123456"), Ct);

        await act.Should().ThrowAsync<InvalidCodeException>();
    }

    [Fact]
    public async Task ResendVerificationAsync_WaitsForTheCooldownBetweenEmails()
    {
        StoredAlice(confirmed: false);

        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        _emails.Sent.Should().HaveCount(1);

        _clock.Advance(EmailCodes.ResendCooldown);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        _emails.Sent.Should().HaveCount(2);
        _codes.All.Should().ContainSingle("a new code replaces the old one");
    }

    [Fact]
    public async Task ResendVerificationAsync_ForUnknownOrConfirmedEmails_SendsNothingAndDoesNotFail()
    {
        ConfirmedAlice();

        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        await _sut.ResendVerificationAsync(new EmailRequest("nobody@example.com"), null, Ct);

        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task ForgotAndResetPassword_ChangesThePasswordAndLogsIn()
    {
        var alice = ConfirmedAlice();

        await _sut.ForgotPasswordAsync(new EmailRequest("alice@example.com"), "es", Ct);
        _emails.Sent.Single().Subject.Should().StartWith("Restablece tu contraseña");
        var response = await _sut.ResetPasswordAsync(new ResetPasswordRequest("alice@example.com", LastCode(), "N3wPassword"), Ct);

        alice.PasswordHash.Should().Be("hashed:N3wPassword");
        response.User.Id.Should().Be(alice.Id);
        _codes.All.Should().BeEmpty();
    }

    [Fact]
    public async Task ResetPasswordAsync_ConfirmsAnUnconfirmedEmailToo()
    {
        var alice = StoredAlice(confirmed: false);
        await _sut.ForgotPasswordAsync(new EmailRequest("alice@example.com"), null, Ct);

        await _sut.ResetPasswordAsync(new ResetPasswordRequest("alice@example.com", LastCode(), "N3wPassword"), Ct);

        alice.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task ResetPasswordAsync_WithAVerificationCode_Fails()
    {
        StoredAlice(confirmed: false);
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);

        var act = () => _sut.ResetPasswordAsync(new ResetPasswordRequest("alice@example.com", LastCode(), "N3wPassword"), Ct);

        await act.Should().ThrowAsync<InvalidCodeException>();
    }

    [Fact]
    public async Task ForgotPasswordAsync_ForAnUnknownEmail_SendsNothingAndDoesNotFail()
    {
        await _sut.ForgotPasswordAsync(new EmailRequest("nobody@example.com"), null, Ct);

        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task SendingFails_TheCodeIsDroppedSoTheUserCanAskAgainRightAway()
    {
        StoredAlice(confirmed: false);
        _emails.FailNext = true;

        var act = () => _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);

        await act.Should().ThrowAsync<EmailDeliveryException>();
        _codes.All.Should().BeEmpty();
        await _sut.ResendVerificationAsync(new EmailRequest("alice@example.com"), null, Ct);
        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task LoginAsync_WithAnUnconfirmedEmail_SendsACodeAndThrows()
    {
        StoredAlice(confirmed: false);

        var act = () => _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);

        await act.Should().ThrowAsync<EmailNotConfirmedException>();
        _emails.Sent.Should().ContainSingle();
        _tokens.DidNotReceive().CreateToken(Arg.Any<User>());
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenForThatUser()
    {
        var alice = ConfirmedAlice();

        var response = await _sut.LoginAsync(new LoginRequest(" ALICE@example.com ", "Passw0rd!"), null, Ct);

        response.User.Id.Should().Be(alice.Id);
        response.AccessToken.Should().Be(Token.Token);
        _tokens.Received(1).CreateToken(alice);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsInvalidCredentials()
    {
        ConfirmedAlice();

        var act = () => _sut.LoginAsync(new LoginRequest("alice@example.com", "WrongPassw0rd"), null, Ct);

        await act.Should().ThrowAsync<InvalidCredentialsException>();
        _tokens.DidNotReceive().CreateToken(Arg.Any<User>());
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsTheSameInvalidCredentialsError()
    {
        _users.GetByEmailAsync("nobody@example.com", Ct).Returns((User?)null);

        var act = () => _sut.LoginAsync(new LoginRequest("nobody@example.com", "Passw0rd!"), null, Ct);

        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }

    [Fact]
    public async Task GetProfileAsync_ReturnsTheUser()
    {
        var alice = User.Create("Alice", "alice@example.com", "hash");
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        var profile = await _sut.GetProfileAsync(alice.Id, Ct);

        profile.Should().BeEquivalentTo(new { alice.Id, Name = "Alice", Email = "alice@example.com" });
    }

    [Fact]
    public async Task GetProfileAsync_WithUnknownUser_ThrowsNotFound()
    {
        var unknownId = Guid.NewGuid();
        _users.GetByIdAsync(unknownId, Ct).Returns((User?)null);

        var act = () => _sut.GetProfileAsync(unknownId, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task StartDemoAsync_LogsInAsTheAliceOfANewDemoCopy()
    {
        var alice = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _demo.CreateAsync(Ct).Returns(alice);

        var response = await _sut.StartDemoAsync(Ct);

        response.User.Should().BeEquivalentTo(new { alice.Id, Name = "Alice", IsDemo = true });
        response.AccessToken.Should().Be(Token.Token);
    }

    [Fact]
    public async Task EndDemoAsync_DeletesTheUsersDemoCopy()
    {
        var sandboxId = Guid.NewGuid();
        var alice = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", sandboxId);
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        await _sut.EndDemoAsync(alice.Id, Ct);

        await _demo.Received(1).DeleteAsync(sandboxId, Ct);
    }

    [Fact]
    public async Task EndDemoAsync_ForARealAccount_DeletesNothing()
    {
        var real = User.Create("Alice", "alice@example.com", "hash");
        _users.GetByIdAsync(real.Id, Ct).Returns(real);

        await _sut.EndDemoAsync(real.Id, Ct);

        await _demo.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfileAsync_RenamesTheUser()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        var result = await _sut.UpdateProfileAsync(alice.Id, new UpdateProfileRequest(" Alice Smith "), Ct);

        result.Name.Should().Be("Alice Smith");
        await _unitOfWork.Received().SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithTheRightCurrentPassword_ChangesIt()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        await _sut.ChangePasswordAsync(alice.Id, new ChangePasswordRequest("Passw0rd!", "N3wPassword"), Ct);

        alice.PasswordHash.Should().Be("hashed:N3wPassword");
    }

    [Fact]
    public async Task ChangePasswordAsync_WithAWrongCurrentPassword_FailsOnThatField()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        var act = () => _sut.ChangePasswordAsync(alice.Id, new ChangePasswordRequest("Wrong1234", "N3wPassword"), Ct);

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should()
            .ContainSingle(e => e.PropertyName == "CurrentPassword");
        alice.PasswordHash.Should().Be("hashed:Passw0rd!");
    }

    [Fact]
    public async Task ChangePasswordAsync_ForADemoPerson_IsForbidden()
    {
        var demo = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _users.GetByIdAsync(demo.Id, Ct).Returns(demo);

        var act = () => _sut.ChangePasswordAsync(demo.Id, new ChangePasswordRequest("Passw0rd!", "N3wPassword"), Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task UpdatePixKeyAsync_WithAValidKey_SavesItAndReturnsIt()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        var result = await _sut.UpdatePixKeyAsync(alice.Id, new UpdatePixKeyRequest("+5511987654321"), Ct);

        alice.PixKey.Should().Be("+5511987654321");
        result.PixKey.Should().Be("+5511987654321");
        await _unitOfWork.Received().SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task UpdatePixKeyAsync_WithAnEmptyKey_RemovesIt()
    {
        var alice = ConfirmedAlice();
        alice.ChangePixKey("alice@example.com");
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);

        await _sut.UpdatePixKeyAsync(alice.Id, new UpdatePixKeyRequest(""), Ct);

        alice.PixKey.Should().BeNull();
    }

    [Fact]
    public async Task UpdatePixKeyAsync_WithAnInvalidKey_ThrowsValidation()
    {
        var act = () => _sut.UpdatePixKeyAsync(Guid.NewGuid(), new UpdatePixKeyRequest("12345678900"), Ct);

        await act.Should().ThrowAsync<ValidationException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_GivesARefreshTokenThatTradesForANewSession()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);
        var login = await _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);

        var refreshed = await _sut.RefreshAsync(new RefreshRequest(login.RefreshToken), Ct);

        login.RefreshToken.Should().NotBeNullOrEmpty();
        login.RefreshTokenExpiresAt.Should().BeAfter(login.ExpiresAt);
        refreshed.RefreshToken.Should().NotBe(login.RefreshToken);
        refreshed.AccessToken.Should().Be(Token.Token);
    }

    [Fact]
    public async Task RefreshAsync_ReusingAnOldToken_EndsEverySession()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);
        var login = await _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);
        var refreshed = await _sut.RefreshAsync(new RefreshRequest(login.RefreshToken), Ct);

        var reuse = () => _sut.RefreshAsync(new RefreshRequest(login.RefreshToken), Ct);
        var afterTheft = () => _sut.RefreshAsync(new RefreshRequest(refreshed.RefreshToken), Ct);

        await reuse.Should().ThrowAsync<InvalidRefreshTokenException>();
        await afterTheft.Should().ThrowAsync<InvalidRefreshTokenException>("the stolen family is revoked");
    }

    [Fact]
    public async Task RefreshAsync_AfterLogoutOrExpiry_Fails()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);
        var first = await _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);
        var second = await _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);

        await _sut.LogoutAsync(new RefreshRequest(first.RefreshToken), Ct);
        _clock.Advance(RefreshTokens.Lifetime + TimeSpan.FromMinutes(1));

        await ((Func<Task>)(() => _sut.RefreshAsync(new RefreshRequest(first.RefreshToken), Ct)))
            .Should().ThrowAsync<InvalidRefreshTokenException>();
        await ((Func<Task>)(() => _sut.RefreshAsync(new RefreshRequest(second.RefreshToken), Ct)))
            .Should().ThrowAsync<InvalidRefreshTokenException>();
    }

    [Fact]
    public async Task ChangePasswordAsync_EndsTheOtherSessions()
    {
        var alice = ConfirmedAlice();
        _users.GetByIdAsync(alice.Id, Ct).Returns(alice);
        var login = await _sut.LoginAsync(new LoginRequest("alice@example.com", "Passw0rd!"), null, Ct);

        await _sut.ChangePasswordAsync(alice.Id, new ChangePasswordRequest("Passw0rd!", "N3wPassword"), Ct);

        var act = () => _sut.RefreshAsync(new RefreshRequest(login.RefreshToken), Ct);
        await act.Should().ThrowAsync<InvalidRefreshTokenException>();
    }
}

/// <summary>Keeps codes in a list, like the real repository: removals apply right away.</summary>
internal sealed class InMemoryCodes : IOneTimeCodeRepository
{
    public List<OneTimeCode> All { get; } = [];

    public Task<OneTimeCode?> GetLatestAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken) =>
        Task.FromResult(All.Where(c => c.UserId == userId && c.Purpose == purpose).MaxBy(c => c.CreatedAt));

    public Task RemoveAllAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken)
    {
        All.RemoveAll(c => c.UserId == userId && c.Purpose == purpose);
        return Task.CompletedTask;
    }

    public void Add(OneTimeCode code) => All.Add(code);

}

internal sealed class CapturingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public bool FailNext { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (FailNext)
        {
            FailNext = false;
            throw new EmailDeliveryException("Provider down.");
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

internal sealed class ManualClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>Keeps refresh tokens in a list, like the real repository.</summary>
internal sealed class InMemoryRefreshTokens : IRefreshTokenRepository
{
    public List<RefreshToken> All { get; } = [];

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(All.FirstOrDefault(t => t.TokenHash == tokenHash));

    public void Add(RefreshToken token) => All.Add(token);

    public Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        All.Where(t => t.UserId == userId).ToList().ForEach(t => t.Revoke(now));
        return Task.CompletedTask;
    }
}
