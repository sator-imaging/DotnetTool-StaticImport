// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal static class HttpAppClient
{
    public static TimeSpan Timeout { get; internal set; } = TimeSpan.FromSeconds(10);

    public static HttpClient Shared
    {
        get
        {
            var client = cache_client.Value;

            return client;
        }
    }

    private static readonly Lazy<HttpClient> cache_client = new(
        static () =>
        {
            // Don't dispose: This client is shared for the lifetime of the process
            var client = new HttpClient();

            client.DefaultRequestHeaders.UserAgent.Clear();
            client.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue(SR.UserAgentName, SR.UserAgentVersion)
            );

            client.Timeout = Timeout;

            return client;
        },
        isThreadSafe: true
    );
}
