// SECURITY-CRITICAL: requires independent review
// The IP recorded in audit_events is the connection address after ForwardedHeaders, which trusts only the
// configured proxy networks (CON-001 §2.6). X-Forwarded-For is never read here.
using System.Net;
using Headroom.Application.Abstractions;

namespace Headroom.Api.Auth;

/// <summary>Request facts for auditing.</summary>
internal sealed class RequestMetadata(IHttpContextAccessor accessor) : IRequestMetadata
{
    /// <inheritdoc />
    public IPAddress? ClientIp
    {
        get
        {
            var address = accessor.HttpContext?.Connection.RemoteIpAddress;
            return address?.IsIPv4MappedToIPv6 == true ? address.MapToIPv4() : address;
        }
    }

    /// <inheritdoc />
    public string? UserAgent
    {
        get
        {
            var value = accessor.HttpContext?.Request.Headers.UserAgent.ToString();
            return string.IsNullOrEmpty(value) ? null : value;
        }
    }
}
