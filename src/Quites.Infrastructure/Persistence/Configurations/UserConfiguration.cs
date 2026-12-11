using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();

        builder.Property(u => u.Name).HasMaxLength(User.MaxNameLength).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(User.MaxEmailLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PixKey).HasMaxLength(PixKeys.MaxLength);
        builder.Property(u => u.PhotoKey).HasMaxLength(300);

        // The real guarantee that e-mails are unique (the application check alone can race).
        builder.HasIndex(u => u.Email).IsUnique();

        // Deleting a demo copy and cleaning up old ones both look users up by sandbox.
        builder.HasIndex(u => u.DemoSandboxId);

        builder.Property<DateTimeOffset>(QuitesDbContext.CreatedAtColumn);
    }
}
