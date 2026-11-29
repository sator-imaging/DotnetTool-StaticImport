// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System.Text;
using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport.Tests;

public class FileProviderTests
{
    // A dummy provider for a custom scheme
    private class DummyProvider : IFileProvider
    {
        public ValueTask<byte[]?> TryGetContentAsync(string uri, CancellationToken ct = default) =>
            new(Encoding.UTF8.GetBytes("dummy content"));

        public ValueTask<DateTimeOffset?> TryGetLastModifiedDateAsync(
            string uri,
            CancellationToken ct = default
        ) => new(DateTimeOffset.Now);

        public string GetOutputFilePath(
            Uri uri,
            string outputDirOrFilePath,
            string? outputFilePrefix
        ) => "dummy_path";
    }

    [Test]
    public void FileProviderRegistrationTest()
    {
        AppCore.RegisterFileProvider("dummy", new DummyProvider());
    }

    [Test]
    public async Task FileProviderTest()
    {
        // Create a dummy file for testing
        string testFilePath = Path.GetTempFileName();

        const string testFileContent = "Hello, World!";

        File.WriteAllText(testFilePath, testFileContent);

        try
        {
            var fileProvider = LocalFileProvider.Instance;

            // Test GetContent
            var content = await fileProvider.TryGetContentAsync(testFilePath);

            await Assert.That(content).IsNotNull();
            await Assert.That(Encoding.UTF8.GetString(content)).IsEqualTo(testFileContent);

            // Test GetLastModifiedDate
            var lastModified = await fileProvider.TryGetLastModifiedDateAsync(testFilePath);

            await Assert.That(lastModified).IsNotNull();

            // Test non-existent file
            var nonExistentPath = "nonexistent.txt";
            content = await fileProvider.TryGetContentAsync(nonExistentPath);

            await Assert.That(content).IsNull();

            lastModified = await fileProvider.TryGetLastModifiedDateAsync(nonExistentPath);

            await Assert.That(lastModified).IsNull();
        }
        finally
        {
            File.Delete(testFilePath);
        }
    }
}
