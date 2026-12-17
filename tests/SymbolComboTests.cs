// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

namespace SatorImaging.DotnetTool.StaticImport.Tests;

#pragma warning disable TUnitAssertions0016 // DO NOT use IsEquivalentTo that does not use Equals internally. INCORRECT!!

public class SymbolComboTests
{
    [Test]
    public async Task SymbolCombo_Equality()
    {
        var fooOnlyArray = new[] { "FOO" };

        await Assert.That(new SymbolCombo("FOO")).IsEqualTo(new SymbolCombo(ref fooOnlyArray));
        await Assert.That(fooOnlyArray).IsNotNull();

        var empty = Array.Empty<string>();
        var emptyStringArray = new[] { "   " };

        var defaultValue = default(SymbolCombo);
        var defaultCtor = new SymbolCombo();
        var fromEmptyString = new SymbolCombo("");
        var fromWhiteSpaceString = new SymbolCombo("   ");
        var fromEmptyArray = new SymbolCombo(ref empty);
        var fromEmptyStringArray = new SymbolCombo(ref emptyStringArray);

        await Assert.That(defaultValue).IsEqualTo(defaultValue);
        await Assert.That(defaultValue).IsEqualTo(defaultCtor);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyString);
        await Assert.That(defaultValue).IsEqualTo(fromWhiteSpaceString);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyArray);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyStringArray);

        await Assert.That(empty).IsNotNull();
        await Assert.That(emptyStringArray).IsNotNull();
    }
}
