using System.IO.Compression;
using System.Text;
using Solution.IO;

namespace Solution.Tests;

public class ZipTests
{
    [Fact]
    public void ZipAndUnZip_RoundTripsAllEntries()
    {
        var zip = new ZIP();
        var files = new Dictionary<string, byte[]>
        {
            ["documents/first.txt"] = Encoding.UTF8.GetBytes("contenuto uno"),
            ["second.txt"] = Encoding.UTF8.GetBytes("contenuto due")
        };

        var archive = zip.Zip(files);
        var extracted = zip.UnZip(archive);

        Assert.NotEmpty(archive);
        Assert.Equal(files.Keys.Order(), extracted.Keys.Order());
        Assert.Equal(files["documents/first.txt"], extracted["documents/first.txt"]);
        Assert.Equal(files["second.txt"], extracted["second.txt"]);
    }

    [Fact]
    public void UnZip_RejectsPathTraversalEntries()
    {
        using var archive = new MemoryStream();
        using (var zipArchive = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zipArchive.CreateEntry("../unsafe.txt");
            using var entryStream = entry.Open();
            var content = Encoding.UTF8.GetBytes("unsafe");
            entryStream.Write(content, 0, content.Length);
        }

        Assert.Throws<InvalidOperationException>(() => new ZIP().UnZip(archive.ToArray()));
    }
}
