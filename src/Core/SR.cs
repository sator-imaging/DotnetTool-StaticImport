// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

namespace SatorImaging.DotnetTool.StaticImport.Core;

/// <summary>
/// Contains shared values used by the application.
/// </summary>
internal static class SR
{
    public static class Result
    {
        public const int Succeeded = 0;
        public const int ErrorUncategorized = 1;
    }

    public const int DefaultListCapacity = 8;

    public const string UserAgentName =
        $"{nameof(SatorImaging)}.{nameof(DotnetTool)}.{nameof(StaticImport)}";
    public const string UserAgentVersion = "3.1.0";

    // https://cli.github.com/manual/gh_help_environment
    public const string GitHubTokenVarName1st = "GH_TOKEN";
    public const string GitHubTokenVarName2nd = "GITHUB_TOKEN";

    public static readonly string[] GitHubTokenVarNames =
    [
        GitHubTokenVarName1st,
        GitHubTokenVarName2nd,
    ];

    public const string EXT_CS = ".cs";

    public const string FileScheme = "file";
    public const string FileSchemeFull = FileScheme + ":";

    public const string HttpScheme = "http";
    public const string HttpsScheme = "https";
    public const string HttpsSchemeFull = HttpsScheme + "://";

    public const string GitHubScheme = "github";
    public const string GitHubSchemeFull = GitHubScheme + ":";
    public const string GitHubHostName = "https://github.com";
    public const string GitHubApiHostName = "https://api.github.com";
    public const string GitHubRawContentHostName = "https://raw.githubusercontent.com";
}
