using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PizzaTracking.Application.Common.Interfaces;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace PizzaTracking.Infrastructure.Identity;

/// <summary>Stateless signed link: orderId(16) + expiry(8) + HMAC(16).</summary>
internal sealed class TrackingLinkService(IOptions<JwtOptions> jwt, TimeProvider clock) : ITrackingLinkService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(6);
    // Separate key derived from the JWT secret: one purpose per key.
    private readonly byte[] _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(jwt.Value.Key), "tracking-link-v1"u8);

    public TrackingLink Create(Guid orderId)
    {
        var expires = clock.GetUtcNow().Add(Lifetime);
        var bytes = new byte[40];
        orderId.TryWriteBytes(bytes);
        BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(16), expires.ToUnixTimeSeconds());
        HMACSHA256.HashData(_key, bytes.AsSpan(0, 24)).AsSpan(0, 16).CopyTo(bytes.AsSpan(24));
        return new TrackingLink(Base64UrlEncoder.Encode(bytes), expires.UtcDateTime);
    }

    public Guid? Validate(string token)
    {
        if (token is not { Length: 54 }) return null;
        byte[] bytes;
        try { bytes = Base64UrlEncoder.DecodeBytes(token); }
        catch (FormatException) { return null; }
        if (bytes.Length != 40) return null;

        var expected = HMACSHA256.HashData(_key, bytes.AsSpan(0, 24)).AsSpan(0, 16);
        if (!CryptographicOperations.FixedTimeEquals(expected, bytes.AsSpan(24))) return null;
        if (BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(16)) < clock.GetUtcNow().ToUnixTimeSeconds()) return null;
        return new Guid(bytes.AsSpan(0, 16));
    }
}
