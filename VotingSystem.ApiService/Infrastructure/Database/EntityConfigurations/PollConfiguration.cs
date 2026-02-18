using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using VotingSystem.ApiService.Polls;

namespace VotingSystem.ApiService.Infrastructure.Database.EntityConfigurations;

public sealed class PollConfiguration : IEntityTypeConfiguration<Poll>
{
    public void Configure(EntityTypeBuilder<Poll> builder)
    {
        builder.ToTable("Polls");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Question)
            .IsRequired()
            .HasMaxLength(500);

        builder
            .HasMany(p => p.Answers)
            .WithOne(a => a.Poll)
            .HasForeignKey(a => a.PollId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
