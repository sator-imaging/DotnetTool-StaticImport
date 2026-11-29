// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport.Tests;

public class GitHubUrlBuilderTests
{
    [Test]
    public async Task GitHubUrlBuilderTest()
    {
        foreach (
            var url in new string[]
            {
                "git",
                "github",
                "github:",
                "github:/",
                "github:@",
                "github:@/",
                "github:u@",
                "github:u@/",
                "github:@r",
                "github:@r/",
                "github:u@r",
                "github:u@r/",
                "github:u@r/b",
                "github:u@r/b/",
            }
        )
        {
            await Assert.That(() => GitHubFileProvider.ParseUrl(url)).Throws<ArgumentException>();
        }

        var correctGitHubUrl = "github:u@r/b/f";

        await Assert
            .That(GitHubFileProvider.ParseUrl(correctGitHubUrl))
            .IsEqualTo(("u", "r", "b", "f"));
    }
}
