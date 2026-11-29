// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal static class AppCore
{
    private static readonly Dictionary<string, IFileProvider> _fileProviders = new();

    static AppCore()
    {
        _fileProviders[SR.HttpsScheme] = HttpFileProvider.Instance;
        _fileProviders[SR.HttpScheme] = HttpFileProvider.Instance;
        _fileProviders[SR.GitHubScheme] = GitHubFileProvider.Instance;
        _fileProviders[SR.FileScheme] = LocalFileProvider.Instance;
    }

    public static void RegisterFileProvider(string scheme, IFileProvider provider)
    {
        _fileProviders[scheme] = provider;
    }

    public static async ValueTask<int> ProcessAsync(
        string[] inputUrlOrFilePaths,
        string outputDirOrFilePath,
        string? outputFilePrefix,
        string? newNamespace,
        bool forceOverwrite,
        bool makeTypeInternal,
        CancellationToken ct = default
    )
    {
        bool isCSharpScriptMode = makeTypeInternal || newNamespace != null;

        const int SingleInputCount = 1;

        bool isOutputDirectory = Directory.Exists(outputDirOrFilePath);
        if (!isOutputDirectory)
        {
            if (inputUrlOrFilePaths.Length > SingleInputCount)
            {
                Logger.Error(
                    $"output file is specified for multiple inputs: {outputDirOrFilePath}"
                );

                return SR.Result.ErrorUncategorized;
            }
        }

        var typeMigrator = new TypeMigrator(newNamespace, makeTypeInternal);

        foreach (var inputUrlOrPath in inputUrlOrFilePaths)
        {
            IFileProvider? fileProvider;
            string outputPath = outputDirOrFilePath;

            if (Uri.TryCreate(inputUrlOrPath, UriKind.Absolute, out var inputUri))
            {
                if (
                    !_fileProviders.TryGetValue(inputUri.Scheme, out fileProvider)
                    || fileProvider == null
                )
                {
                    Logger.Error($"Unsupported URI scheme: {inputUri.Scheme}");

                    return SR.Result.ErrorUncategorized;
                }

                outputPath = fileProvider.GetOutputFilePath(
                    inputUri,
                    outputDirOrFilePath,
                    outputFilePrefix
                );
            }
            else
            {
                // Not an absolute URI, assume it's a local file path.
                fileProvider = LocalFileProvider.Instance;

                if (isOutputDirectory)
                {
                    string fileName = Path.GetFileName(inputUrlOrPath);
                    outputPath = Path.Combine(outputDirOrFilePath, (outputFilePrefix + fileName));
                }
            }

            var sourceLastModified = await fileProvider.TryGetLastModifiedDateAsync(
                inputUrlOrPath,
                ct
            );

            if (sourceLastModified == null)
            {
                Logger.Error($"Input not found or could not be accessed: {inputUrlOrPath}");

                return SR.Result.ErrorUncategorized;
            }

            string resultMessage = string.Empty;
            var outputInfo = new FileInfo(outputPath);
            if (outputInfo.Exists)
            {
                if (!forceOverwrite)
                {
                    if (sourceLastModified.Value.ToUniversalTime() <= outputInfo.LastWriteTimeUtc)
                    {
                        Logger.Important($"Up to date: {outputPath}");

                        continue;
                    }

                    if (!Logger.CanReadKey)
                    {
                        Logger.Error(
                            $"Failed to read key input. Set force overwrite option to copy file: {outputPath}"
                        );

                        return SR.Result.ErrorUncategorized;
                    }

                    var choice = Logger.ReadKey($"File exists ({outputPath})  overwrite? [N/y]: ");

                    if (choice.Key != ConsoleKey.Y)
                    {
                        Logger.Important($"Skipped: {outputPath}");

                        continue;
                    }
                }

                resultMessage = "[overwritten] ";
            }

            var contentBytes = await fileProvider.TryGetContentAsync(inputUrlOrPath, ct);
            if (contentBytes == null)
            {
                Logger.Error($"Failed to get content for: {inputUrlOrPath}");

                return SR.Result.ErrorUncategorized;
            }

            bool applyCSharpScriptFilter = isCSharpScriptMode && IsCSharpScriptFile(outputPath);
            if (applyCSharpScriptFilter)
            {
                await Task.Run(
                    // Allow allocation
                    async () =>
                    {
                        Logger.Important("");

                        var transformedBytes = typeMigrator.Transform(contentBytes);

                        await File.WriteAllBytesAsync(outputPath, transformedBytes, ct);
                    },
                    ct
                );

                resultMessage += $"File written: {outputPath}";
            }
            else
            {
                await File.WriteAllBytesAsync(outputPath, contentBytes, ct);

                resultMessage += $"File copied: {outputPath}";
            }

            File.SetLastWriteTimeUtc(outputPath, sourceLastModified.Value.UtcDateTime);

            Logger.Important(resultMessage);
            Logger.Important("");
        }

        return SR.Result.Succeeded;
    }

    private static bool IsCSharpScriptFile(string filePath)
    {
        return filePath.EndsWith(SR.EXT_CS, StringComparison.OrdinalIgnoreCase);
    }
}
