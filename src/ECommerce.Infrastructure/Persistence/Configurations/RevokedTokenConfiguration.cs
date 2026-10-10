using ECommerce.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Persistence.Configurations;

public sealed class RevokedTokenConfiguration : IEntityTypeConfiguration<RevokedToken>
{
    public void Configure(EntityTypeBuilder<RevokedToken> builder)
    {
        builder.ToTable("RevokedTokens");

        // The jti is unique per token, so it is the key: the check on every request is a primary-key lookup.
        builder.HasKey(t => t.TokenId);

        builder.Property(t => t.TokenId)
            .HasMaxLength(RevokedToken.TokenIdMaxLength);

        builder.Property(t => t.ExpiresAtUtc)
            .IsRequired();

        builder.Property(t => t.RevokedAtUtc)
            .IsRequired();

        // Lets a future cleanup job delete rows whose token has expired anyway.
        builder.HasIndex(t => t.ExpiresAtUtc)
            .HasDatabaseName("IX_RevokedTokens_ExpiresAtUtc");
    }
}
