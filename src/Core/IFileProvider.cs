// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.DotnetTool.StaticImport.Core;

/// <summary>
/// Provides a mechanism to access file content and metadata.
/// </summary>
internal interface IFileProvider
{
    /// <summary>
    /// Tries to get the last modified date of a file.
    /// </summary>
    /// <param name="uri">The URI of the file.</param>
    /// <param name="ct">A cancellation token.</param>
    /// <returns>
    /// A <see cref="DateTimeOffset"/> if the file exists and its last modified date is available;
    /// otherwise, <c>null</c>. For remote resources without a Last-Modified header, the current
    /// date and time is returned.
    /// </returns>
    ValueTask<DateTimeOffset?> TryGetLastModifiedDateAsync(
        string uri,
        CancellationToken ct = default
    );

    /// <summary>
    /// Tries to get the content of a file.
    /// </summary>
    /// <param name="uri">The URI of the file.</param>
    /// <param name="ct">A cancellation token.</param>
    /// <returns>
    /// A byte array if the content is retrieved; otherwise, <c>null</c> if the resource is not
    /// found or a remote request fails.
    /// </returns>
    ValueTask<byte[]?> TryGetContentAsync(string uri, CancellationToken ct = default);

    /// <summary>
    /// Gets the output file path for a given URI.
    /// </summary>
    /// <param name="uri">The input URI.</param>
    /// <param name="outputDirOrFilePath">The base output directory or file path.</param>
    /// <param name="outputFilePrefix">An optional prefix for the output filename.</param>
    /// <returns>
    /// The path formed from the output directory, optional prefix, and URI's file name when the
    /// output path is an existing directory; otherwise, <paramref name="outputDirOrFilePath"/>.
    /// </returns>
    string GetOutputFilePath(Uri uri, string outputDirOrFilePath, string? outputFilePrefix);
}
