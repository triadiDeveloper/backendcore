using System.Buffers.Binary;
using System.Security.Cryptography;

namespace BackendCore.Application.Mfa;

public sealed class TotpService
{
    public string GenerateCode(ReadOnlySpan<byte> secret, DateTimeOffset timestamp)
    {
        var counter = (ulong)Math.Max(0, timestamp.ToUnixTimeSeconds() / 30);
        Span<byte> message = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(message, counter);
        using var hmac = new HMACSHA1(secret.ToArray());
        var hash = hmac.ComputeHash(message.ToArray());
        var offset = hash[^1] & 0x0f;
        var value = ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    public bool Verify(ReadOnlySpan<byte> secret, string code, DateTimeOffset timestamp, int toleranceWindows = 1)
    {
        if (toleranceWindows < 0 || toleranceWindows > 2 || code.Length != 6 || code.Any(c => c is < '0' or > '9')) return false;
        for (var offset = -toleranceWindows; offset <= toleranceWindows; offset++)
        {
            var expected = GenerateCode(secret, timestamp.AddSeconds(offset * 30));
            if (CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(expected), System.Text.Encoding.ASCII.GetBytes(code))) return true;
        }
        return false;
    }
}
