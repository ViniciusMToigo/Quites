using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Description).HasMaxLength(Expense.MaxDescriptionLength).IsRequired();

        // numeric(12,2): exact money arithmetic, up to 9,999,999,999.99.
        builder.Property(e => e.Amount).HasPrecision(12, 2);

        builder.Property(e => e.Date);

        // Stored by name ("Percentage"), readable in the database and safe if the enum is reordered.
        builder.Property(e => e.SplitMethod).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Category).HasMaxLength(ExpenseCategories.MaxLength);
        builder.Property(e => e.ReceiptKey).HasMaxLength(300);
        builder.Property(e => e.ReceiptContentType).HasMaxLength(100);

        // Deleting a group deletes its expenses.
        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(e => e.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.PaidByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting an expense deletes its shares.
        builder.HasMany(e => e.Shares)
            .WithOne()
            .HasForeignKey(s => s.ExpenseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(e => e.Shares)
            .HasField("_shares")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Listing a group's expenses by date is the most common query.
        builder.HasIndex(e => new { e.GroupId, e.Date });

        builder.Property<DateTimeOffset>(QuitesDbContext.CreatedAtColumn);
    }
}
