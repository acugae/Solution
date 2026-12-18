namespace Solution.IO;
public class ZIP
{
    /// <summary>
    /// Limite massimo di dimensione per l'estrazione (default: 100MB).
    /// Previene attacchi Zip Bomb.
    /// </summary>
    public static long MaxExtractSize { get; set; } = 100 * 1024 * 1024; // 100MB default
    
    /// <summary>
    /// Numero massimo di file da estrarre (default: 10000).
    /// </summary>
    public static int MaxFileCount { get; set; } = 10000;
    
    public byte[] CompressObject(object obj, bool leaveOpen = false)
    {
        byte[] raw = Binary.ObjectToByteArray(obj) ?? Array.Empty<byte>();
        using MemoryStream ms = new MemoryStream();
        using (GZipStream zs = new GZipStream(ms, CompressionMode.Compress, leaveOpen: true))
        {
            zs.Write(raw, 0, raw.Length);
        }
        return ms.ToArray();
    }

    public T? DecompressObject<T>(byte[] data, bool leaveOpen = false)
    {
        if (data == null || data.Length == 0)
            return default;

        using MemoryStream ms = new MemoryStream(data);
        using GZipStream zs = new GZipStream(ms, CompressionMode.Decompress, leaveOpen);
        using MemoryStream output = new MemoryStream();
        byte[] buffer = new byte[8192];
        long total = 0;
        int read;
        while ((read = zs.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > MaxExtractSize)
                throw new InvalidOperationException($"Zip bomb protection: decompressed object exceeds size limit ({MaxExtractSize / (1024 * 1024)}MB)");
            output.Write(buffer, 0, read);
        }
        return Binary.ByteArrayToObject<T>(output.ToArray());
    }

    public object? DecompressObject(byte[] data, bool leaveOpen = false)
        => DecompressObject<object>(data, leaveOpen);

    public byte[] Zip(Dictionary<string, byte[]> files)
    {
        using var outputMemStream = new MemoryStream();
        using (var archive = new ZipArchive(outputMemStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                var entry = archive.CreateEntry(file.Key, CompressionLevel.Optimal);
                using var entryStream = entry.Open();
                entryStream.Write(file.Value, 0, file.Value.Length);
            }
        }
        return outputMemStream.ToArray();
    }

    public Dictionary<string, byte[]> UnZip(byte[] ZipFile)
    {
        Dictionary<string, byte[]> oResult = new Dictionary<string, byte[]>();
        long totalExtracted = 0;
        int fileCount = 0;
        byte[] buffer = new byte[8192];
        
        using (var inputStream = new MemoryStream(ZipFile))
        using (var archive = new ZipArchive(inputStream, ZipArchiveMode.Read))
        {
            foreach (var currentEntry in archive.Entries)
            {
                if (string.IsNullOrEmpty(currentEntry.Name) && (currentEntry.FullName.EndsWith('/') || currentEntry.FullName.EndsWith('\\')))
                    continue;

                // Protezione Zip Bomb: verifica numero file
                fileCount++;
                if (fileCount > MaxFileCount)
                    throw new InvalidOperationException($"Zip bomb protection: exceeded maximum file count ({MaxFileCount})");
                
                // Protezione Path Traversal: verifica nome file (inclusi path radicati, drive-relative, NUL e traversal)
                string entryName = currentEntry.FullName;
                if (string.IsNullOrWhiteSpace(entryName)
                    || entryName.Contains('\0')
                    || entryName.Contains("..")
                    || Path.IsPathRooted(entryName)
                    || entryName.StartsWith('/')
                    || entryName.StartsWith('\\')
                    || entryName.Contains(':'))
                {
                    throw new InvalidOperationException($"Zip entry contains invalid path: {entryName}");
                }

                // Protezione Zip Bomb reale: conta i byte effettivamente decompressi (non l'header Size)
                using var entryStream = currentEntry.Open();
                using var entryMs = new MemoryStream();
                int bytesRead;
                while ((bytesRead = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    totalExtracted += bytesRead;
                    if (totalExtracted > MaxExtractSize)
                        throw new InvalidOperationException($"Zip bomb protection: extracted content exceeds size limit ({MaxExtractSize / (1024 * 1024)}MB)");
                    entryMs.Write(buffer, 0, bytesRead);
                }

                oResult[entryName] = entryMs.ToArray();
            }
        }
        return oResult;
    }
}
