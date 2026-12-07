using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Carburo.Auth.Security;

/// <summary>
/// Clave RSA con la que Auth firma los JWT (RS256). La privada nunca sale de este servicio;
/// la pública se publica como JWKS para que el resto de servicios validen los tokens solos.
/// Se persiste en disco (volumen en Docker) para que reiniciar no invalide los tokens.
/// </summary>
public sealed class SigningKeyProvider
{
    public SigningKeyProvider(IOptions<AuthTokenOptions> options, ILogger<SigningKeyProvider> logger)
    {
        var path = options.Value.PrivateKeyPath;
        var rsa = RSA.Create();

        if (File.Exists(path))
        {
            rsa.ImportFromPem(File.ReadAllText(path));
        }
        else
        {
            rsa.KeySize = 2048;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, rsa.ExportPkcs8PrivateKeyPem());
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            logger.LogWarning("No existía clave de firma JWT: se ha generado una nueva en {Path}", path);
        }

        var publicParams = rsa.ExportParameters(includePrivateParameters: false);
        var keyId = Base64UrlEncoder.Encode(SHA256.HashData(publicParams.Modulus!))[..16];

        SigningKey = new RsaSecurityKey(rsa) { KeyId = keyId };
        PublicKey = new RsaSecurityKey(publicParams) { KeyId = keyId };
        SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256);

        var jwk = JsonWebKeyConverter.ConvertFromRSASecurityKey(PublicKey);
        jwk.Use = "sig";
        jwk.Alg = SecurityAlgorithms.RsaSha256;
        PublicJwk = jwk;
    }

    public RsaSecurityKey SigningKey { get; }
    public RsaSecurityKey PublicKey { get; }
    public SigningCredentials SigningCredentials { get; }
    public JsonWebKey PublicJwk { get; }
}
