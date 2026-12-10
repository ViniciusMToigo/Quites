using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> builder)
    {
        builder.ToTable("group_members");

        // Composite key: a user can be in a group only once.
        builder.HasKey(m => new { m.GroupId, m.UserId });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // When they joined: if the manager leaves, the member who joined first takes over.
        builder.Property<DateTimeOffset>(QuitesDbContext.CreatedAtColumn);
    }
}
