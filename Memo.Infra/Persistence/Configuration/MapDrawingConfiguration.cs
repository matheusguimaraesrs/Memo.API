using System.Text.Json;
using Memo.Domain.Entities;
using Memo.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class MapDrawingConfiguration : IEntityTypeConfiguration<MapDrawing>
{
    public void Configure(EntityTypeBuilder<MapDrawing> builder)
    {
        builder.ToTable("MapDrawings");
        builder.HasKey(drawing => drawing.Id);
        builder.Property(drawing => drawing.Id).ValueGeneratedNever();
        builder.Property(drawing => drawing.Code).IsRequired().HasMaxLength(7);
        builder.Property(drawing => drawing.Name).IsRequired().HasMaxLength(150);
        builder.Property(drawing => drawing.Content)
            .IsRequired()
            .HasColumnType("jsonb")
            .HasConversion(
                content => JsonSerializer.Serialize(content, JsonSerializerOptions.Web),
                json => JsonSerializer.Deserialize<MapContent>(json, JsonSerializerOptions.Web)!);
        builder.HasIndex(drawing => drawing.Code)
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
    }
}
