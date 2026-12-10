using FluentValidation;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Security;
using Quites.Application.Common.Exceptions;
using Quites.Application.Users;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

public sealed class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IDemoSandbox demoSandbox,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = User.NormalizeEmail(request.Email);

        // Fast, friendly check. The unique index on Users.Email is the real guarantee against races.
        if (await users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = User.Create(request.Name, email, passwordHasher.Hash(request.Password));
        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        return CreateResponse(user);
    }

    public async Task<AuthResponse> StartDemoAsync(CancellationToken cancellationToken)
    {
        var alice = await demoSandbox.CreateAsync(cancellationToken);
        return CreateResponse(alice);
    }

    public async Task EndDemoAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);

        // Only demo copies are ever deleted; for a real account this does nothing.
        if (user?.DemoSandboxId is Guid sandboxId)
        {
            await demoSandbox.DeleteAsync(sandboxId, cancellationToken);
        }
    }

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        return UserDto.From(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var token = tokenService.CreateToken(user);
        return new AuthResponse(UserDto.From(user), token.Token, token.ExpiresAt);
    }
}
