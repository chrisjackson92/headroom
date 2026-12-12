// SECURITY-CRITICAL: requires independent review
// T-036 acceptance: FsCheck round trip; tampered ciphertext, nonce, tag or wrapped key fails; plaintext never
// reaches a log. The Key Vault wrapper is exercised against a fake crypto client (no real vault is available).
using System.Security.Cryptography;
using Azure.Security.KeyVault.Keys;
using Azure.Security.KeyVault.Keys.Cryptography;
using FsCheck.Xunit;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Headroom.Application.Tests.Security;

/// <summary>Tests of <see cref="EnvelopeEncryptor"/> and the key wrappers.</summary>
public sealed class EnvelopeEncryptorTests : IDisposable
{
    private static readonly byte[] Context = "connection-1"u8.ToArray();
    private readonly CapturingLoggerProvider _logs = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _logs.Dispose();

    /// <summary>Anything encrypted decrypts to itself, for any plaintext and context.</summary>
    /// <param name="secret">Random bytes, turned into text.</param>
    /// <param name="context">Random context.</param>
    /// <returns>Whether the round trip held.</returns>
    [Property]
    public bool RoundTripRestoresPlaintext(byte[] secret, byte[] context)
    {
        var plaintext = Convert.ToBase64String(secret ?? []);
        var encryptor = NewEncryptor();
        var sealedSecret = encryptor.EncryptAsync(plaintext, context ?? [], Token).GetAwaiter().GetResult();
        return encryptor.DecryptAsync(sealedSecret, context ?? [], Token).GetAwaiter().GetResult() == plaintext;
    }

    /// <summary>Two encryptions of the same text share nothing: fresh data key and nonce each time.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task EncryptingTwiceGivesDifferentBytes()
    {
        var encryptor = NewEncryptor();
        var first = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);
        var second = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);

        first.Ciphertext.ShouldNotBe(second.Ciphertext);
        first.WrappedDataKey.ShouldNotBe(second.WrappedDataKey);
        first.KeyVersion.ShouldBe(LocalDevKeyWrapper.Version);
    }

    /// <summary>A flipped bit in the nonce, the ciphertext or the tag fails authentication.</summary>
    /// <param name="region">Which part to alter.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData("nonce")]
    [InlineData("ciphertext")]
    [InlineData("tag")]
    public async Task TamperedCiphertextFails(string region)
    {
        var encryptor = NewEncryptor();
        var stored = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);
        var altered = (byte[])stored.Ciphertext.Clone();
        var index = region switch
        {
            "nonce" => 0,
            "ciphertext" => EnvelopeEncryptor.NonceBytes,
            _ => altered.Length - 1,
        };
        altered[index] ^= 0x01;

        await Should.ThrowAsync<CryptographicException>(
            () => encryptor.DecryptAsync(stored with { Ciphertext = altered }, Context, Token));
    }

    /// <summary>A flipped bit in the wrapped data key fails.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task TamperedWrappedKeyFails()
    {
        var encryptor = NewEncryptor();
        var stored = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);
        var altered = (byte[])stored.WrappedDataKey.Clone();
        altered[^1] ^= 0x01;

        await Should.ThrowAsync<CryptographicException>(
            () => encryptor.DecryptAsync(stored with { WrappedDataKey = altered }, Context, Token));
    }

    /// <summary>A different context, an unknown key version, another KEK, or truncated bytes all fail.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task WrongContextVersionKekOrLengthFails()
    {
        var encryptor = NewEncryptor();
        var stored = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);

        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored, "connection-2"u8.ToArray(), Token));
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { KeyVersion = "local-v2" }, Context, Token));
        await Should.ThrowAsync<CryptographicException>(() => NewEncryptor(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))).DecryptAsync(stored, Context, Token));
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { Ciphertext = [1, 2, 3] }, Context, Token));
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { Ciphertext = [] }, Context, Token));
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { WrappedDataKey = [1, 2, 3] }, Context, Token));
    }

    /// <summary>The plaintext, the ciphertext and the data key never appear in log output or exception text.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task PlaintextNeverReachesLogsOrExceptions()
    {
        const string plaintext = "access-sandbox-0a1b2c3d-very-secret-token";
        var encryptor = NewEncryptor();
        var stored = await encryptor.EncryptAsync(plaintext, Context, Token);
        (await encryptor.DecryptAsync(stored, Context, Token)).ShouldBe(plaintext);

        var altered = (byte[])stored.Ciphertext.Clone();
        altered[^1] ^= 0x01;
        var failure = await Should.ThrowAsync<CryptographicException>(
            () => encryptor.DecryptAsync(stored with { Ciphertext = altered }, Context, Token));

        var everything = string.Join('\n', _logs.Lines.Append(failure.ToString()).Append(stored.ToString()));
        everything.ShouldNotBeEmpty();
        everything.ShouldNotContain(plaintext);
        everything.ShouldNotContain(Convert.ToBase64String(stored.Ciphertext));
        everything.ShouldNotContain(Convert.ToBase64String(stored.WrappedDataKey));
        everything.ShouldNotContain(Convert.ToHexString(stored.Ciphertext), Case.Insensitive);
        _logs.Lines.ShouldContain(l => l.Contains("key version", StringComparison.Ordinal));
    }

    /// <summary>The local wrapper rejects a missing, malformed or short key.</summary>
    [Fact]
    public void LocalWrapperRequiresAThirtyTwoByteKey()
    {
        Should.Throw<InvalidOperationException>(() => new LocalDevKeyWrapper(Options.Create(new CryptoOptions())));
        Should.Throw<InvalidOperationException>(() => new LocalDevKeyWrapper(Options.Create(new CryptoOptions { LocalDevKek = Convert.ToBase64String(new byte[16]) })));
        Should.Throw<FormatException>(() => new LocalDevKeyWrapper(Options.Create(new CryptoOptions { LocalDevKek = "not base64!" })));
    }

    /// <summary>The Key Vault wrapper wraps with the current key and unwraps with the recorded version.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task KeyVaultWrapperRoundTripsAndPinsTheVersion()
    {
        var vault = new FakeVault();
        var encryptor = new EnvelopeEncryptor(
            new KeyVaultKeyWrapper(new Uri("https://vault.test/keys/hr-kek"), vault.ClientFor),
            _logs.CreateLogger<EnvelopeEncryptor>());

        var stored = await encryptor.EncryptAsync("access-sandbox-secret", Context, Token);

        stored.KeyVersion.ShouldBe("v1");
        (await encryptor.DecryptAsync(stored, Context, Token)).ShouldBe("access-sandbox-secret");
        vault.UnwrapUris.ShouldHaveSingleItem().AbsoluteUri.ShouldBe("https://vault.test/keys/hr-kek/v1");
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { KeyVersion = "../v2" }, Context, Token));
        await Should.ThrowAsync<CryptographicException>(() => encryptor.DecryptAsync(stored with { KeyVersion = " " }, Context, Token));
    }

    private EnvelopeEncryptor NewEncryptor(string? kek = null)
    {
        var options = Options.Create(new CryptoOptions { LocalDevKek = kek ?? Convert.ToBase64String(new byte[32]) });
        return new EnvelopeEncryptor(new LocalDevKeyWrapper(options), _logs.CreateLogger<EnvelopeEncryptor>());
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _lines = [];

        public IReadOnlyList<string> Lines
        {
            get
            {
                lock (_lines)
                {
                    return [.. _lines];
                }
            }
        }

        public ILogger<T> CreateLogger<T>() => new Logger<T>(this);

        public ILogger CreateLogger(string categoryName) => new Logger<object>(this);

        public void Dispose()
        {
        }

        private void Add(string line)
        {
            lock (_lines)
            {
                _lines.Add(line);
            }
        }

        private sealed class Logger<T>(CapturingLoggerProvider owner) : ILogger<T>
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                owner.Add($"{logLevel}: {formatter(state, exception)} {exception}");
        }
    }

    // Stands in for the vault: an AES key per "version" does the wrapping.
    private sealed class FakeVault
    {
        private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

        public List<Uri> UnwrapUris { get; } = [];

        public CryptographyClient ClientFor(Uri uri) => new FakeClient(this, uri);

        private sealed class FakeClient(FakeVault vault, Uri uri) : CryptographyClient
        {
            public override Task<WrapResult> WrapKeyAsync(KeyWrapAlgorithm algorithm, byte[] key, CancellationToken cancellationToken = default)
            {
                algorithm.ShouldBe(KeyWrapAlgorithm.RsaOaep256);
                var wrapped = new byte[key.Length];
                for (var i = 0; i < key.Length; i++)
                {
                    wrapped[i] = (byte)(key[i] ^ vault._key[i]);
                }

                return Task.FromResult(CryptographyModelFactory.WrapResult($"{uri.AbsoluteUri}/v1", wrapped, algorithm));
            }

            public override Task<UnwrapResult> UnwrapKeyAsync(KeyWrapAlgorithm algorithm, byte[] encryptedKey, CancellationToken cancellationToken = default)
            {
                vault.UnwrapUris.Add(uri);
                var key = new byte[encryptedKey.Length];
                for (var i = 0; i < key.Length; i++)
                {
                    key[i] = (byte)(encryptedKey[i] ^ vault._key[i]);
                }

                return Task.FromResult(CryptographyModelFactory.UnwrapResult(uri.AbsoluteUri, key, algorithm));
            }
        }
    }
}
