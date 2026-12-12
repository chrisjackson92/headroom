// SECURITY-CRITICAL: requires independent review
// T-040 acceptance: an invalid, stale or forged Plaid-Verification JWT is rejected; nothing but a genuine, fresh
// ES256 token over the exact body is accepted.
using System.Text;
using Headroom.Infrastructure.Providers.Fake;
using Headroom.Infrastructure.Providers.Plaid;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Headroom.Application.Tests.Providers;

/// <summary>Tests of <see cref="PlaidWebhookVerifier"/>.</summary>
public sealed class PlaidWebhookVerifierTests : IDisposable
{
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("""{"webhook_type":"TRANSACTIONS","webhook_code":"SYNC_UPDATES_AVAILABLE","item_id":"item-1"}""");

    private readonly FakeWebhookSigner _signer = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private long Now => _clock.GetUtcNow().ToUnixTimeSeconds();

    /// <inheritdoc />
    public void Dispose() => _signer.Dispose();

    /// <summary>A fresh token over the exact body verifies and reports the hash and iat.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task GenuineTokenVerifies()
    {
        var result = await NewVerifier().VerifyAsync(_signer.Sign(Body, Now), Body, Token);

        result.ShouldNotBeNull();
        result.IssuedAt.ShouldBe(Now);
        result.BodySha256.Length.ShouldBe(64);
    }

    /// <summary>Changing a single byte of the body, or the token, breaks verification.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task TamperedBodyOrTokenIsRejected()
    {
        var verifier = NewVerifier();
        var token = _signer.Sign(Body, Now);
        var tampered = (byte[])Body.Clone();
        tampered[10] ^= 1;

        (await verifier.VerifyAsync(token, tampered, Token)).ShouldBeNull();
        (await verifier.VerifyAsync(token[..^2] + "AA", Body, Token)).ShouldBeNull();
        (await verifier.VerifyAsync(_signer.Sign(Body, Now, bodyHash: new string('0', 64)), Body, Token)).ShouldBeNull();
    }

    /// <summary>A token signed by someone else's key is a forgery.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ForgedSignatureIsRejected() =>
        (await NewVerifier().VerifyAsync(_signer.SignWithOtherKey(Body, Now), Body, Token)).ShouldBeNull();

    /// <summary>Only ES256 is accepted, whatever the key would allow.</summary>
    /// <param name="algorithm">Claimed algorithm.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData("none")]
    [InlineData("HS256")]
    [InlineData("RS256")]
    [InlineData("es256")]
    public async Task OtherAlgorithmsAreRejected(string algorithm) =>
        (await NewVerifier().VerifyAsync(_signer.Sign(Body, Now, algorithm), Body, Token)).ShouldBeNull();

    /// <summary>Tokens older than 5 minutes (or from the future) are stale.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task StaleAndFutureTokensAreRejected()
    {
        var verifier = NewVerifier();

        (await verifier.VerifyAsync(_signer.Sign(Body, Now - 301), Body, Token)).ShouldBeNull();
        (await verifier.VerifyAsync(_signer.Sign(Body, Now + 301), Body, Token)).ShouldBeNull();
        (await verifier.VerifyAsync(_signer.Sign(Body, Now - 299), Body, Token)).ShouldNotBeNull();
    }

    /// <summary>A key Plaid has retired no longer verifies anything.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task RetiredKeyIsRejected()
    {
        _signer.KeyExpiredAt = _clock.GetUtcNow().AddMinutes(-1);

        (await NewVerifier().VerifyAsync(_signer.Sign(Body, Now), Body, Token)).ShouldBeNull();
    }

    /// <summary>Missing, empty and malformed tokens are rejected without asking Plaid for anything.</summary>
    /// <param name="token">Header value.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("a.b")]
    [InlineData("a.b.c")]
    [InlineData("...")]
    [InlineData("eyJhbGciOiJFUzI1NiJ9.e30.AAAA")]
    public async Task MalformedTokensAreRejectedWithoutAKeyFetch(string? token)
    {
        var result = await NewVerifier().VerifyAsync(token, Body, Token);

        result.ShouldBeNull();
        _signer.Fetches.ShouldBe(0);
    }

    /// <summary>A found key is cached; an unknown key ID is cached as unknown and refetched only after its TTL.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task KeysAreCachedPositivelyAndNegatively()
    {
        var verifier = NewVerifier();
        (await verifier.VerifyAsync(_signer.Sign(Body, Now), Body, Token)).ShouldNotBeNull();
        (await verifier.VerifyAsync(_signer.Sign(Body, Now), Body, Token)).ShouldNotBeNull();
        _signer.Fetches.ShouldBe(1);

        using var stranger = new FakeWebhookSigner();
        var strangerToken = stranger.Sign(Body, Now);
        (await verifier.VerifyAsync(strangerToken, Body, Token)).ShouldBeNull();
        (await verifier.VerifyAsync(strangerToken, Body, Token)).ShouldBeNull();
        _signer.Fetches.ShouldBe(2);

        _clock.Advance(PlaidWebhookVerifier.UnknownKeyTtl + TimeSpan.FromSeconds(1));
        (await verifier.VerifyAsync(stranger.Sign(Body, Now), Body, Token)).ShouldBeNull();
        _signer.Fetches.ShouldBe(3);
    }

    /// <summary>An attacker choosing key IDs cannot drive more than the allowed number of fetches per minute.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task KeyFetchesAreRateLimited()
    {
        var verifier = NewVerifier();
        for (var i = 0; i < PlaidWebhookVerifier.MaxFetchesPerMinute + 5; i++)
        {
            using var stranger = new FakeWebhookSigner();
            (await verifier.VerifyAsync(stranger.Sign(Body, Now), Body, Token)).ShouldBeNull();
        }

        _signer.Fetches.ShouldBe(PlaidWebhookVerifier.MaxFetchesPerMinute);
        (await verifier.VerifyAsync(_signer.Sign(Body, Now), Body, Token)).ShouldBeNull("the budget is spent, even for the real key");

        _clock.Advance(TimeSpan.FromMinutes(2));
        (await verifier.VerifyAsync(_signer.Sign(Body, Now), Body, Token)).ShouldNotBeNull();
    }

    private PlaidWebhookVerifier NewVerifier() => new(_signer, _clock, NullLogger<PlaidWebhookVerifier>.Instance);
}
