using Quites.Domain.Users;

namespace Quites.Application.Abstractions.Persistence;

public interface IOneTimeCodeRepository
{
    /// <summary>The most recent code of the user for this purpose, used or not, expired or not.</summary>
    Task<OneTimeCode?> GetLatestAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken);

    /// <summary>Removes every code of the user for this purpose (on success, or when a new one replaces them).</summary>
    Task RemoveAllAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken);

    void Add(OneTimeCode code);
}
