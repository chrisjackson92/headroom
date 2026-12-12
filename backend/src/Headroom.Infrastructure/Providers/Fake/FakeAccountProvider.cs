// An in-memory, scripted IAccountProvider for tests and CI (BLU-003 §9: "fake IAccountProvider with scripted pages").
// It is never registered by the application: only tests call AddFakeAccountProvider. It holds no real secrets; the
// "credentials" it issues are random strings so decryption and redaction behave like the real thing.
using System.Globalization;
using System.Security.Cryptography;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Headroom.Infrastructure.Providers.Fake;

/// <summary>One scripted institution item inside <see cref="FakeAccountProvider"/>.</summary>
public sealed class FakeItem
{
    private readonly List<SyncBatch> _pages = [];

    /// <summary>Provider item ID.</summary>
    public required string ItemId { get; init; }

    /// <summary>The accounts reported when the item is linked.</summary>
    public List<ProviderAccount> Accounts { get; init; } = [];

    /// <summary>Set to make the next sync (once) throw this exception, e.g. <see cref="ProviderReauthRequiredException"/>.</summary>
    public Exception? NextSyncError { get; set; }

    /// <summary>Whether <see cref="IAccountProvider.RevokeAsync"/> was called for this item.</summary>
    public bool Revoked { get; set; }

    /// <summary>Set to make revoke throw (provider outage).</summary>
    public bool RevokeFails { get; set; }

    /// <summary>Number of <see cref="IAccountProvider.SyncAsync"/> calls served.</summary>
    public int SyncCalls { get; set; }

    /// <summary>Cursors received by sync, in order (<c>null</c> for the first sync).</summary>
    public List<string?> CursorsSeen { get; } = [];

    /// <summary>Appends a page. Pages are served in order, one per cursor step.</summary>
    /// <param name="accounts">Accounts with balances (defaults to <see cref="Accounts"/>).</param>
    /// <param name="added">Added transactions.</param>
    /// <param name="modified">Modified transactions.</param>
    /// <param name="removed">Removed transaction IDs.</param>
    /// <returns>This item.</returns>
    public FakeItem AddPage(
        IReadOnlyList<ProviderAccount>? accounts = null,
        IEnumerable<ProviderTransaction>? added = null,
        IEnumerable<ProviderTransaction>? modified = null,
        IEnumerable<string>? removed = null)
    {
        _pages.Add(new SyncBatch(accounts ?? Accounts, [.. added ?? []], [.. modified ?? []], [.. removed ?? []], null, false));
        return this;
    }

    internal SyncBatch Serve(string? cursor)
    {
        CursorsSeen.Add(cursor);
        SyncCalls++;
        var index = cursor is null ? 0 : int.Parse(cursor["c".Length..], CultureInfo.InvariantCulture);
        if (index >= _pages.Count)
        {
            return new SyncBatch(Accounts, [], [], [], cursor, false);
        }

        return _pages[index] with { NextCursor = $"c{index + 1}", HasMore = index + 1 < _pages.Count };
    }
}

/// <summary>Scripted <see cref="IAccountProvider"/>, shared by every environment in tests.</summary>
public sealed class FakeAccountProvider(TimeProvider? time = null) : IAccountProvider, IAccountProviderResolver
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly Dictionary<string, FakeItem> _byPublicToken = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FakeItem> _byAccessToken = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <inheritdoc />
    public ProviderCode Code => ProviderCode.Plaid;

    /// <summary>When set, link-token creation throws this.</summary>
    public Exception? LinkSessionError { get; set; }

    /// <summary>Environments the resolver has been asked for (test evidence).</summary>
    public List<ProviderEnvironment> ResolvedEnvironments { get; } = [];

    /// <summary>When <c>false</c>, resolving production throws <c>real_linking_disabled</c> like an unconfigured Plaid.</summary>
    public bool ProductionConfigured { get; set; } = true;

    /// <summary>Number of <see cref="CompleteLinkAsync"/> calls (token exchanges).</summary>
    public int ExchangeCalls { get; private set; }

    /// <summary>Whether the last link session was an update-mode session.</summary>
    public bool LastSessionWasUpdateMode { get; private set; }

    /// <summary>Registers an item that a public token will exchange for.</summary>
    /// <param name="publicToken">The public token the test will submit.</param>
    /// <param name="item">The item.</param>
    /// <returns>The item.</returns>
    public FakeItem Script(string publicToken, FakeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_gate)
        {
            _byPublicToken[publicToken] = item;
        }

        return item;
    }

    /// <summary>The item behind an access token (decrypted by the code under test).</summary>
    /// <param name="credential">Credential.</param>
    /// <returns>The item.</returns>
    public FakeItem ItemFor(ProviderCredential credential)
    {
        ArgumentNullException.ThrowIfNull(credential);
        lock (_gate)
        {
            return _byAccessToken.TryGetValue(credential.Secret, out var item)
                ? item
                : throw new ProviderReauthRequiredException("Unknown credential.");
        }
    }

    /// <inheritdoc />
    public IAccountProvider Resolve(ProviderCode provider, ProviderEnvironment environment)
    {
        lock (_gate)
        {
            ResolvedEnvironments.Add(environment);
        }

        return environment == ProviderEnvironment.Production && !ProductionConfigured
            ? throw new ForbiddenException("Linking real accounts is not enabled.", ErrorCodes.RealLinkingDisabled)
            : this;
    }

    /// <inheritdoc />
    public Task<LinkSession> CreateLinkSessionAsync(LinkRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (LinkSessionError is { } error)
        {
            throw error;
        }

        LastSessionWasUpdateMode = request.UpdateCredential is not null;
        return Task.FromResult(new LinkSession($"link-fake-{Guid.NewGuid():N}", _time.GetUtcNow().AddMinutes(30)));
    }

    /// <inheritdoc />
    public Task<LinkResult> CompleteLinkAsync(CompleteLinkRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            ExchangeCalls++;
            if (!_byPublicToken.Remove(request.PublicToken, out var item))
            {
                throw DomainValidationException.ForField("publicToken", "The bank connection expired. Start the connection again.");
            }

            var access = "access-fake-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            _byAccessToken[access] = item;
            return Task.FromResult(new LinkResult(new ProviderCredential(access), item.ItemId, item.Accounts));
        }
    }

    /// <inheritdoc />
    public Task<SyncBatch> SyncAsync(ProviderCredential credential, string? cursor, CancellationToken cancellationToken)
    {
        var item = ItemFor(credential);
        lock (_gate)
        {
            if (item.NextSyncError is { } error)
            {
                item.NextSyncError = null;
                throw error;
            }

            return Task.FromResult(item.Serve(cursor));
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<HoldingSnapshot>> GetHoldingsAsync(ProviderCredential credential, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<HoldingSnapshot>>([]);

    /// <inheritdoc />
    public Task RevokeAsync(ProviderCredential credential, CancellationToken cancellationToken)
    {
        var item = ItemFor(credential);
        if (item.RevokeFails)
        {
            throw new ProviderUnavailableException("The bank connection service is unavailable. Try again later.");
        }

        item.Revoked = true;
        return Task.CompletedTask;
    }
}

/// <summary>Registration of the scripted provider for tests.</summary>
public static class FakeAccountProviderSetup
{
    /// <summary>Replaces the provider resolver with <paramref name="provider"/>.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="provider">The scripted provider the test controls.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddFakeAccountProvider(this IServiceCollection services, FakeAccountProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        services.RemoveAll<IAccountProviderResolver>();
        services.AddSingleton(provider);
        services.AddSingleton<IAccountProviderResolver>(provider);
        return services;
    }
}
