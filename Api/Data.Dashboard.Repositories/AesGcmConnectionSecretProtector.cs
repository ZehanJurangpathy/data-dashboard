using System.Security.Cryptography;
using System.Text;
using Data.Dashboard.Application;

namespace Data.Dashboard.Repositories;

public sealed class AesGcmConnectionSecretProtector : IConnectionSecretProtector
{
    private static readonly byte[] AssociatedData = "DataDashboard.SqlServerConnection.v1"u8.ToArray();
    private readonly byte[] _key;

    public AesGcmConnectionSecretProtector(byte[] key)
    {
        if (key.Length != 32)
        {
            throw new ArgumentException("The connection encryption key must contain 32 bytes.", nameof(key));
        }

        _key = key.ToArray();
    }

    public string Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];
        try
        {
            using var aes = new AesGcm(_key, tag.Length);
            aes.Encrypt(nonce, plaintextBytes, ciphertext, tag, AssociatedData);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintextBytes);
        }

        var protectedBytes = new byte[nonce.Length + tag.Length + ciphertext.Length];
        nonce.CopyTo(protectedBytes, 0);
        tag.CopyTo(protectedBytes, nonce.Length);
        ciphertext.CopyTo(protectedBytes, nonce.Length + tag.Length);
        CryptographicOperations.ZeroMemory(plaintextBytes);
        return $"v1.{Convert.ToBase64String(protectedBytes)}";
    }

    public string Unprotect(string ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        if (!ciphertext.StartsWith("v1.", StringComparison.Ordinal))
        {
            throw new CryptographicException("The stored connection secret has an unsupported format.");
        }

        var protectedBytes = Convert.FromBase64String(ciphertext[3..]);
        if (protectedBytes.Length < 28)
        {
            throw new CryptographicException("The stored connection secret is invalid.");
        }

        var nonce = protectedBytes.AsSpan(0, 12);
        var tag = protectedBytes.AsSpan(12, 16);
        var encrypted = protectedBytes.AsSpan(28);
        var plaintext = new byte[encrypted.Length];
        try
        {
            using (var aes = new AesGcm(_key, tag.Length))
            {
                aes.Decrypt(nonce, encrypted, tag, plaintext, AssociatedData);
            }

            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
