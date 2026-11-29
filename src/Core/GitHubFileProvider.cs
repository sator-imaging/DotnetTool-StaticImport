// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal class GitHubFileProvider : IFileProvider
{
    [DoesNotReturn]
    private static void ThrowArgumentException(string message, ReadOnlySpan<char> input) =>
        throw new ArgumentException(message + input.ToString());

    internal static (string userName, string repoName, string REF, string filePath) ParseUrl(
        ReadOnlySpan<char> input
    )
    {
        if (!input.StartsWith(SR.GitHubSchemeFull, StringComparison.Ordinal))
        {
            ThrowArgumentException("invalid git url: ", input);
        }

        input = input[SR.GitHubSchemeFull.Length..];

        int pos_pathStart = input.IndexOf('/');
        if (pos_pathStart < 0)
        {
            ThrowArgumentException("file path is not found: ", input);
        }

        var userAndRepo = input[..pos_pathStart];

        int index_atMark = userAndRepo.IndexOf('@');
        if (index_atMark < 0)
        {
            ThrowArgumentException("user and repo name is not found: ", input);
        }

        string userName = userAndRepo[..index_atMark].ToString();
        string repoName = userAndRepo[(index_atMark + 1)..pos_pathStart].ToString();

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(repoName))
        {
            ThrowArgumentException("user or repo name is empty: ", input);
        }

        string filePath = input[(pos_pathStart + 1)..].ToString();

        int index_REF = filePath.IndexOf('/');
        if (index_REF < 0)
        {
            ThrowArgumentException("no branch, tag or commit hash: ", input);
        }

        string REF = filePath[..index_REF];
        if (string.IsNullOrWhiteSpace(REF))
        {
            ThrowArgumentException("branch, tag or commit hash is empty: ", input);
        }

        filePath = filePath[(index_REF + 1)..];

        if (string.IsNullOrWhiteSpace(filePath))
        {
            ThrowArgumentException("file path is empty: ", input);
        }

        Logger.Debug($"GitHub User: {userName}");
        Logger.Debug($"GitHub Repo: {repoName}");
        Logger.Debug($"Github Refs: {REF}");
        Logger.Debug($"Github Path: {filePath}");

        return (userName, repoName, REF, filePath);
    }

    private static Uri BuildContentUrl(
        string userName,
        string repoName,
        string REF,
        string filePath
    )
    {
        var url = new Uri($"{SR.GitHubRawContentHostName}/{userName}/{repoName}/{REF}/{filePath}");

        Logger.Debug($"GitHub Content URL: {url}");

        return url;
    }

    private static Uri BuildApiUrl(string userName, string repoName, string REF, string filePath)
    {
        var url = new Uri(
            $"{SR.GitHubApiHostName}/repos/{userName}/{repoName}/commits?sha={REF}&path=/{filePath}"
        );

        Logger.Debug($"GitHub Commits API: {url}");

        return url;
    }

    public static GitHubFileProvider Instance
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get;
        set;
    } = new();

    protected GitHubFileProvider() { }

    public AuthenticationHeaderValue? GitHubToken
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get;
        private set;
    }

    public void Initialize()
    {
        foreach (
            var varName in ImmutableArray.Create(SR.GitHubTokenVarName1st, SR.GitHubTokenVarName2nd)
        )
        {
            var token = Environment.GetEnvironmentVariable(
                varName,
                EnvironmentVariableTarget.Process
            )
                ?? Environment.GetEnvironmentVariable(varName, EnvironmentVariableTarget.User)
                ?? Environment.GetEnvironmentVariable(varName, EnvironmentVariableTarget.Machine);

            if (!string.IsNullOrWhiteSpace(token))
            {
                GitHubToken = new("Bearer", token);

                Logger.Important($"'{varName}' was loaded");

                break;
            }
        }
    }

    private async Task<HttpResponseMessage?> SendRequestAsync(
        HttpMethod method,
        string url,
        CancellationToken ct
    )
    {
        try
        {
            var client = HttpAppClient.Shared;

            using var req = new HttpRequestMessage(method, url);

            req.Headers.Authorization = GitHubToken;

            return await client.SendAsync(req, ct);
        }
        catch (HttpRequestException e)
        {
            Logger.Warning(e.ToString());

            return null;
        }
    }

    public async ValueTask<DateTimeOffset?> TryGetLastModifiedDateAsync(
        string uri,
        CancellationToken ct = default
    )
    {
        var (userName, repoName, REF, filePath) = ParseUrl(uri);
        var apiUrl = BuildApiUrl(userName, repoName, REF, filePath).ToString();

        using var res = await SendRequestAsync(HttpMethod.Head, apiUrl, ct);

        if (res == null || !res.IsSuccessStatusCode)
        {
            if (res != null)
            {
                Logger.Warning($"{res}");
            }

            return null;
        }

        return res.Content.Headers.LastModified ?? DateTimeOffset.Now;
    }

    public async ValueTask<byte[]?> TryGetContentAsync(string uri, CancellationToken ct = default)
    {
        var (userName, repoName, REF, filePath) = ParseUrl(uri);
        var contentUrl = BuildContentUrl(userName, repoName, REF, filePath).ToString();

        using var res = await SendRequestAsync(HttpMethod.Get, contentUrl, ct);

        if (res == null || !res.IsSuccessStatusCode)
        {
            if (res != null)
            {
                Logger.Warning($"{res}");
            }

            return null;
        }

        return await res.Content.ReadAsByteArrayAsync(ct);
    }

    public string GetOutputFilePath(Uri uri, string outputDirOrFilePath, string? outputFilePrefix)
    {
        if (!Directory.Exists(outputDirOrFilePath))
        {
            return outputDirOrFilePath;
        }

        string fileName = Path.GetFileName(uri.AbsolutePath);

        return Path.Combine(outputDirOrFilePath, (outputFilePrefix + fileName));
    }
}
