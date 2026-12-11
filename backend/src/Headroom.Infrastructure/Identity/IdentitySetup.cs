// SECURITY-CRITICAL: requires independent review
// Identity registration on the BLU-002 users table. Password policy: length only (CON-001 §2.5); hashing is the
// Identity v3 default (PBKDF2-HMAC-SHA512, 100,000 iterations).
using Headroom.Application.Abstractions;
using Headroom.Application.Features.Auth;
using Headroom.Domain.Security;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Infrastructure.Identity;

/// <summary>Identity services for the API host.</summary>
public static class IdentitySetup
{
    /// <summary>Registers Identity, its stores and token providers, and <see cref="IUserAccounts"/>.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The Identity builder, so the host can add its sign-in services.</returns>
    public static IdentityBuilder AddHeadroomIdentity(this IServiceCollection services)
    {
        services.AddScoped<IUserAccounts, UserAccounts>();
        var builder = services.AddIdentityCore<User>(o =>
            {
                o.Password.RequiredLength = PasswordRules.MinLength;
                o.Password.RequiredUniqueChars = 1;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.User.RequireUniqueEmail = true;
                o.User.AllowedUserNameCharacters = string.Empty; // the user name is the email address
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = LockoutPolicy.FailureThreshold;
                o.Tokens.PasswordResetTokenProvider = PasswordResetTokenOptions.ProviderName;
            })
            .AddRoles<Role>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddUserStore<HashedRecoveryCodeUserStore>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenOptions.ProviderName);
        return builder;
    }
}
