using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using VotingSystem.ApiService.Polls;

namespace VotingSystem.ApiService.Infrastructure.Database.EntityConfigurations;

public sealed class PollAnswerConfiguration : IEntityTypeConfiguration<PollAnswer>
{
    public void Configure(EntityTypeBuilder<PollAnswer> builder)
    {
        builder.ToTable("PollAnswers");

        builder.HasKey(a => a.Id);
        builder.HasIndex(a=>a.PollId).IsUnique();

        builder.Property(a => a.Answer)
            .IsRequired()
            .HasMaxLength(500);
    }
}
