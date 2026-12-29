using System.Security.Cryptography;
using System.Text;

namespace Facturacion.Shared.Crypto;

/// <summary>
/// Cifrado autenticado AES-256-GCM. El payload incluye versión y key id para rotación.
/// Formato: enc:v1:{keyId}:{base64(nonce|tag|ciphertext)}
/// </summary>
public sealed class AesGcmSecretProtector : ISecretProtector
{
    public const string Prefix = "enc:v1:";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string _currentKeyId;
    private readonly IReadOnlyDictionary<string, byte[]> _keys;

    public AesGcmSecretProtector(string currentKeyId, byte[] currentKey, IReadOnlyDictionary<string, byte[]>? previousKeys = null)
    {
        if (currentKeyId is not { Length: > 0 })
        {
            throw new ArgumentException("El identificador de clave es obligatorio.", nameof(currentKeyId));
        }

        if (currentKey is not { Length: 32 })
        {
            throw new ArgumentException("La clave AES-256 debe tener 32 bytes.", nameof(currentKey));
        }

        _currentKeyId = currentKeyId;
        var keys = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [currentKeyId] = currentKey
        };

        if (previousKeys is not null)
        {
            foreach (var pair in previousKeys)
            {
                if (pair.Value is { Length: 32 })
                {
                    keys[pair.Key] = pair.Value;
                }
            }
        }

        _keys = keys;
    }

    public static AesGcmSecretProtector FromBase64(string currentKeyBase64, string currentKeyId = "k1", string? previousKeyBase64 = null, string previousKeyId = "k0")
    {
        var current = Convert.FromBase64String(currentKeyBase64);
        Dictionary<string, byte[]>? previous = null;
        if (previousKeyBase64 is { Length: > 0 })
        {
            previous = new Dictionary<string, byte[]>
            {
                [previousKeyId] = Convert.FromBase64String(previousKeyBase64)
            };
        }

        return new AesGcmSecretProtector(currentKeyId, current, previous);
    }

    public bool IsProtected(string value) => value is { Length: > 0 } && value.StartsWith(Prefix, StringComparison.Ordinal);

    public string Protect(string plaintext)
    {
        if (plaintext is null)
        {
            throw new ArgumentNullException(nameof(plaintext));
        }

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_keys[_currentKeyId], TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var payload = new byte[NonceSize + TagSize + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, payload, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, payload, NonceSize, TagSize);
        Buffer.BlockCopy(cipherBytes, 0, payload, NonceSize + TagSize, cipherBytes.Length);

        return $"{Prefix}{_currentKeyId}:{Convert.ToBase64String(payload)}";
    }

    public string Unprotect(string protectedValue)
    {
        if (protectedValue is not { Length: > 0 })
        {
            return protectedValue ?? string.Empty;
        }

        if (!IsProtected(protectedValue))
        {
            // Compatibilidad temporal con valores históricos en claro.
            return protectedValue;
        }

        var remainder = protectedValue[Prefix.Length..];
        var separator = remainder.IndexOf(':');
        if (separator <= 0 || separator == remainder.Length - 1)
        {
            throw new CryptographicException("El payload cifrado no tiene un formato válido.");
        }

        var keyId = remainder[..separator];
        if (!_keys.TryGetValue(keyId, out var key))
        {
            throw new CryptographicException($"No hay una clave disponible para key id '{keyId}'.");
        }

        var payload = Convert.FromBase64String(remainder[(separator + 1)..]);
        if (payload.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("El payload cifrado está incompleto.");
        }

        var nonce = payload[..NonceSize];
        var tag = payload[NonceSize..(NonceSize + TagSize)];
        var cipherBytes = payload[(NonceSize + TagSize)..];
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
