using System.Security.Cryptography;

namespace PizzaTracking.Application.Features.Orders.Common;

/// <summary>Human-friendly order number, e.g. "PZ-261110-7KQ2XA" (unique index in DB).</summary>
internal static class OrderNumberGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O/1/I confusion

    public static string Next(DateTime nowUtc)
    {
        Span<char> suffix = stackalloc char[6];
        for (var i = 0; i < suffix.Length; i++)
            suffix[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];

        return $"PZ-{nowUtc:yyMMdd}-{new string(suffix)}";
    }
}
