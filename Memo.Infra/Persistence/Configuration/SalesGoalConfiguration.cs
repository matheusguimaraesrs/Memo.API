using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class SalesGoalConfiguration : IEntityTypeConfiguration<SalesGoal>
{
    public void Configure(EntityTypeBuilder<SalesGoal> builder)
    {
        builder.ToTable("SalesGoals");
        builder.HasKey(goal => goal.Id);
        builder.Property(goal => goal.Id).ValueGeneratedNever();
        builder.Property(goal => goal.MonthlyAmount).IsRequired().HasPrecision(14, 2);
        builder.HasIndex(goal => goal.Year)
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
    }
}
