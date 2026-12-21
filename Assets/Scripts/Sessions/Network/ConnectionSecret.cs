using System;
using System.Security.Cryptography;

// Each player proves who they are with a random secret per room. Other guests only ever see its hash.
internal static class ConnectionSecret
{
    private const int Size = 32;

    public static byte[] Create()
    {
        byte[] secret = new byte[Size];
        RandomNumberGenerator.Fill(secret);
        return secret;
    }

    public static string Hash(byte[] secret)
    {
        if (secret == null || secret.Length != Size) return null;

        using SHA256 algorithm = SHA256.Create();
        return Convert.ToBase64String(algorithm.ComputeHash(secret));
    }
}
