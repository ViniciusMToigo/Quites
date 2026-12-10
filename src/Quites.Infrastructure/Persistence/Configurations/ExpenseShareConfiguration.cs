using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Expenses;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseShareConfiguration : IEntityTypeConfiguration<ExpenseShare>
{
    public void Configure(EntityTypeBuilder<ExpenseShare> builder)
    {
        builder.ToTable("expense_shares");

        builder.HasKey(s => new { s.ExpenseId, s.UserId });

        builder.Property(s => s.Amount).HasPrecision(12, 2);

        // The amount, percentage or number of shares entered for the person; null for an equal split.
        builder.Property(s => s.Value).HasPrecision(12, 2);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
