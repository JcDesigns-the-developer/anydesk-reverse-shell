using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using DeviceSync.Core;

  namespace DeviceSync.Transport;
  
    public static class Tls
    {
          private const string Alias = "update.microsoft-cdn.net";
      
          public static string CertPath => Path.Combine(Paths.InstallDir, "srv.pfx");
          public static string PinPath => Path.Combine(Paths.InstallDir, "pin.txt");
      
          public static X509Certificate2 EnsureServerCert()
          {
              Paths.EnsureInstallDir();
      
              if (File.Exists(CertPath))
                  return new X509Certificate2(CertPath, (string)null,
                      X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet);
      
              using var rsa = RSA.Create(2048);
              var req = new CertificateRequest($"CN={Alias}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
              req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                  new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
      
              var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));
      
              File.WriteAllBytes(CertPath, cert.Export(X509ContentType.Pfx));
              File.WriteAllText(PinPath, cert.GetCertHashString(HashAlgorithmName.SHA256));
      
              Log.Info("generated cert, thumbprint " + cert.GetCertHashString());
              return new X509Certificate2(CertPath, (string)null, X509KeyStorageFlags.Exportable);
          }
      
          public static SslStream Server(Stream inner, X509Certificate2 cert)
          {
              var ssl = new SslStream(inner, false);
              ssl.AuthenticateAsServer(cert, false, System.Security.Authentication.SslProtocols.Tls12, false);
              return ssl;
          }
      
          public static SslStream Client(Stream inner, string host)
          {
              string pin = File.Exists(PinPath) ? File.ReadAllText(PinPath).Trim() : null;
              var ssl = new SslStream(inner, false, (_, cert, _, _) =>
              {
                  if (pin == null) return true;
                  bool ok = string.Equals(cert?.GetCertHashString(HashAlgorithmName.SHA256), pin,
                      StringComparison.OrdinalIgnoreCase);
                  if (!ok) Log.Warn("pin mismatch");
                  return ok;
              });
              ssl.AuthenticateAsClient(host);
              return ssl;
        }
  }