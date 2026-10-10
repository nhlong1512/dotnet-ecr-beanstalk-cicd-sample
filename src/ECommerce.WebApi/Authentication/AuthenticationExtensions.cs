using System.Security.Claims;
using System.Text;
using ECommerce.Application.Abstractions;
using ECommerce.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.WebApi.Authentication;

public static class AuthenticationExtensions
{
    /// <summary>
    /// Validates "Authorization: Bearer {token}" on every request, using the same <see cref="JwtOptions"/>
    /// that <see cref="JwtTokenService"/> uses to issue tokens, so issuing and validating can never drift apart.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Configured through IOptions so it reads the already bound and validated JwtOptions.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Keep claim names as they are in the token ("sub", "email", "jti")
                // instead of mapping them to long Microsoft URIs.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    // Default tolerance is 5 minutes; keep a small one for clock drift between servers.
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                bearer.Events = new JwtBearerEvents
                {
                    // Runs after the signature, issuer, audience and lifetime checks passed:
                    // a valid token can still be rejected here if its owner logged out.
                    OnTokenValidated = async context =>
                    {
                        var tokenId = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                        var revocationStore = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationStore>();

                        if (tokenId is null
                            || await revocationStore.IsRevokedAsync(tokenId, context.HttpContext.RequestAborted))
                        {
                            context.Fail("The access token has been revoked.");
                        }
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }
}
