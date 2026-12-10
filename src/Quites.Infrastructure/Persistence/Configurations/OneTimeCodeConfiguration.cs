using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class OneTimeCodeConfiguration : IEntityTypeConfiguration<OneTimeCode>
{
    public void Configure(EntityTypeBuilder<OneTimeCode> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        // Stored by name ("PasswordReset"), readable in the database.
        builder.Property(c => c.Purpose).HasConversion<string>().HasMaxLength(30);
        // SHA-256 in hex.
        builder.Property(c => c.CodeHash).HasMaxLength(64).IsFixedLength();

        // Deleting a user (a demo copy) deletes their codes.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Codes are always looked up by user and purpose.
        builder.HasIndex(c => new { c.UserId, c.Purpose });
    }
}
