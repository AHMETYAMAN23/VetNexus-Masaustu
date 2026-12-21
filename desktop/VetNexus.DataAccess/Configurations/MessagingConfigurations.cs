using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class MessageTemplateConfiguration() : EntityConfiguration<MessageTemplate>("MessageTemplates")
{
    protected override void Map(EntityTypeBuilder<MessageTemplate> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.Text).HasMaxLength(MessageTemplate.MaxTextLength);
        b.HasIndex(e => e.Type).IsUnique();
    }
}

public class OutgoingMessageConfiguration() : EntityConfiguration<OutgoingMessage>("OutgoingMessages")
{
    protected override void Map(EntityTypeBuilder<OutgoingMessage> b)
    {
        b.Property(e => e.Recipient).HasMaxLength(30);
        b.Property(e => e.Text).HasMaxLength(1000);
        b.Property(e => e.SourceKey).HasMaxLength(120);
        b.HasIndex(e => e.SourceKey).IsUnique();
        b.HasIndex(e => e.Date);
    }
}
