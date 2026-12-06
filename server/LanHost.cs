using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Lostshard.Protocol;

internal sealed class LanHost : IDisposable
{
    private readonly X509Certificate2 certificate;
    private readonly byte[] key = RandomNumberGenerator.GetBytes(32);

    public LanHost()
    {
        using var signingKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=Lostshard private host", signingKey, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        using var issued = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(7));
        // Windows Schannel needs a key it can reopen from the current user's key store.
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var bundle = issued.Export(X509ContentType.Pkcs12, password);
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12(bundle, password, X509KeyStorageFlags.UserKeySet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bundle);
        }
    }

    public string Invitation => ServerTarget.MakeInvitation(certificate.GetCertHash(HashAlgorithmName.SHA256), key);

    public static IEnumerable<IPAddress> PrivateAddresses() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                          adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
        .Select(item => item.Address)
        .Where(ServerTarget.IsPrivateAddress).Distinct();

    public async Task<SslStream?> AcceptAsync(Stream stream, CancellationToken token)
    {
        var secure = new SslStream(stream, leaveInnerStreamOpen: true);
        try
        {
            await secure.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
            {
                ServerCertificate = certificate,
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
            }, token);
            var presented = new byte[key.Length];
            await secure.ReadExactlyAsync(presented, token);
            var valid = CryptographicOperations.FixedTimeEquals(presented, key);
            await secure.WriteAsync(new byte[] { valid ? Handshake.Accepted : Handshake.Incompatible }, token);
            if (valid)
                return secure;
            secure.Dispose();
            return null;
        }
        catch
        {
            secure.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        certificate.Dispose();
        CryptographicOperations.ZeroMemory(key);
    }
}
