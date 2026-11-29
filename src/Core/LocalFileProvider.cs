// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal class LocalFileProvider : IFileProvider
{
    public static LocalFileProvider Instance { get; } = new();

    private LocalFileProvider() { }

    public ValueTask<DateTimeOffset?> TryGetLastModifiedDateAsync(
        string uri,
        CancellationToken ct = default
    )
    {
        return File.Exists(uri)
            ? new ValueTask<DateTimeOffset?>(new DateTimeOffset(File.GetLastWriteTimeUtc(uri)))
            : new ValueTask<DateTimeOffset?>(result: null);
    }

    public async ValueTask<byte[]?> TryGetContentAsync(string uri, CancellationToken ct = default)
    {
        return File.Exists(uri) ? await File.ReadAllBytesAsync(uri, ct) : null;
    }

    public string GetOutputFilePath(Uri uri, string outputDirOrFilePath, string? outputFilePrefix)
    {
        if (!Directory.Exists(outputDirOrFilePath))
        {
            return outputDirOrFilePath;
        }

        string fileName = Path.GetFileName(uri.LocalPath);

        return Path.Combine(outputDirOrFilePath, (outputFilePrefix + fileName));
    }
}
