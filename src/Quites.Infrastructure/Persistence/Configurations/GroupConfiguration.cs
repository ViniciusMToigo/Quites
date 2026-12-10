using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.Name).HasMaxLength(Group.MaxNameLength).IsRequired();
        // Null until the members choose it.
        builder.Property(g => g.Currency).HasMaxLength(3).IsFixedLength();

        // A user who created groups can't be deleted out from under them.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(g => g.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting a group deletes its memberships.
        builder.HasMany(g => g.Members)
            .WithOne()
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF reads and writes the private list directly, keeping the public collection read-only.
        builder.Navigation(g => g.Members)
            .HasField("_members")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property<DateTimeOffset>(QuitesDbContext.CreatedAtColumn);
    }
}
