// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

namespace SatorImaging.DotnetTool.StaticImport.Tests;

#pragma warning disable TUnitAssertions0016 // DO NOT use IsEquivalentTo that does not use Equals internally. INCORRECT!!

public class SymbolComboTests
{
    [Test]
    public async Task SymbolCombo_Equality()
    {
        var fooOnlyList = new List<string>() { "FOO" };

        await Assert.That(new SymbolCombo("FOO")).IsEqualTo(new SymbolCombo(ref fooOnlyList));
        await Assert.That(fooOnlyList).IsNotNull();

        var empty = new List<string>();
        var emptyStringList = new List<string>() { "   " };

        var defaultValue = default(SymbolCombo);
        var defaultCtor = new SymbolCombo();
        var fromEmptyString = new SymbolCombo("");
        var fromWhiteSpaceString = new SymbolCombo("   ");
        var fromEmptyList = new SymbolCombo(ref empty);
        var fromEmptyStringList = new SymbolCombo(ref emptyStringList);

        await Assert.That(defaultValue).IsEqualTo(defaultValue);
        await Assert.That(defaultValue).IsEqualTo(defaultCtor);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyString);
        await Assert.That(defaultValue).IsEqualTo(fromWhiteSpaceString);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyList);
        await Assert.That(defaultValue).IsEqualTo(fromEmptyStringList);

        await Assert.That(empty).IsNotNull();
        await Assert.That(emptyStringList).IsNotNull();
    }
}
