namespace Solution.IO;
public class SFTP : IDisposable
{
    private SftpClient oFTP;
    private PrivateKeyFile? _keyFile;
    private bool _disposed;

    public SFTP(string sUrl, string sUser, string sPassword, int iPort = 22)
    {
        oFTP = new SftpClient(sUrl, iPort, sUser, sPassword);
    }

    public SFTP(string sUrl, string sUser, string sPassword, int iPort, string sPathFileKey)
    {
        _keyFile = new PrivateKeyFile(sPathFileKey);
        try
        {
            var connectionInfo = new Renci.SshNet.ConnectionInfo(sUrl, iPort, sUser,
                                        new PasswordAuthenticationMethod(sUser, sPassword),
                                        new PrivateKeyAuthenticationMethod(sUser, _keyFile));
            oFTP = new SftpClient(connectionInfo);
        }
        catch
        {
            _keyFile.Dispose();
            _keyFile = null;
            throw;
        }
    }

    /// <summary>
    /// Imposta la verifica della fingerprint SHA-256 (Base64, con o senza prefisso "SHA256:") dell'host SSH
    /// per prevenire attacchi Man-in-the-Middle (chiamare prima di Connect()).
    /// </summary>
    public SFTP WithHostKeyFingerprint(string expectedSha256Fingerprint)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256Fingerprint))
            throw new ArgumentNullException(nameof(expectedSha256Fingerprint));

        string expected = expectedSha256Fingerprint.Trim();
        if (expected.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase))
            expected = expected["SHA256:".Length..];
        byte[] expectedBytes = Encoding.UTF8.GetBytes(expected);

        oFTP.HostKeyReceived += (_, e) =>
        {
            string actual = (e.FingerPrintSHA256 ?? string.Empty).Trim();
            if (actual.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase))
                actual = actual["SHA256:".Length..];
            byte[] actualBytes = Encoding.UTF8.GetBytes(actual);
            e.CanTrust = CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
        };
        return this;
    }

    public void Connect()
    {
        oFTP.Connect();
    }
    public bool IsConnect
    {
        get { return oFTP.IsConnected; }
    }
    public void Disconnect() => oFTP.Disconnect();
    public IEnumerable<ISftpFile> List(string sPath)
    {
        return oFTP.ListDirectory(sPath);
    }
    public bool Exists(string sPath)
    {
        return oFTP.Exists(sPath);
    }
    public void Upload(string sPath, byte[] oFile)
    {
        using MemoryStream ms = new MemoryStream(oFile);
        oFTP.UploadFile(ms, sPath);
    }
    public void Upload(string sPath, Stream source)
    {
        oFTP.UploadFile(source, sPath);
    }
    public byte[] Download(string sPath)
    {
        using MemoryStream msResult = new MemoryStream();
        oFTP.DownloadFile(sPath, msResult);
        return msResult.ToArray();
    }
    public void Download(string sPath, Stream destination)
    {
        oFTP.DownloadFile(sPath, destination);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (oFTP?.IsConnected == true)
                oFTP.Disconnect();
            oFTP?.Dispose();
            _keyFile?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
