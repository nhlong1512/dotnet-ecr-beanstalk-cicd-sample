using ECommerce.Application.Abstractions;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Authentication;

public sealed class TokenRevocationStore(AppDbContext dbContext) : ITokenRevocationStore
{
    public async Task RevokeAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        // Logging out twice with the same token is a no-op, not a primary-key violation.
        if (await IsRevokedAsync(tokenId, cancellationToken))
        {
            return;
        }

        dbContext.RevokedTokens.Add(new RevokedToken
        {
            TokenId = tokenId,
            ExpiresAtUtc = expiresAtUtc,
            RevokedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default) =>
        dbContext.RevokedTokens.AnyAsync(t => t.TokenId == tokenId, cancellationToken);
}
