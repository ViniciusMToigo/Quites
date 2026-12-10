using Quites.Domain.Users;

namespace Quites.Application.Abstractions.Demo;

/// <summary>
/// Private demo copies: every "Try the demo" gets its own users, groups, expenses and payments,
/// so visitors never see each other's changes, and logging out throws the copy away.
/// </summary>
public interface IDemoSandbox
{
    /// <summary>Creates a fresh copy of the demo data and returns the user to log in as (Alice).</summary>
    Task<User> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Deletes a demo copy: its users and every group they created, with all their data.</summary>
    Task DeleteAsync(Guid sandboxId, CancellationToken cancellationToken);
}
