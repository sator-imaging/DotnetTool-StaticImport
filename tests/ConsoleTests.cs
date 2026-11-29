// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport.Tests;

public class ConsoleTests
{
    [Test]
    public void ReadKeyTest()
    {
        if (!Logger.CanReadKey)
        {
            Logger.Warning("cannot read key. skipped.");

            return;
        }

        var key = Logger.ReadKey("ReadKey timeout test (1,000ms): ", timeoutMilliseconds: 1000);

        Logger.Important(
            // Allow enum conversion
            $"Modifiers: '{key.Modifiers}'  Key: '{key.Key}'  KeyChar: '{key.KeyChar}'"
        );
    }
}
