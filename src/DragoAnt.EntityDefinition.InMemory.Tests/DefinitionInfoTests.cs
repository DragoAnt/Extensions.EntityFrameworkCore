using System.Globalization;
using DragoAnt.EntityDefinition.Contracts;

namespace DragoAnt.EntityDefinition.InMemory.Tests;

public class DefinitionInfoTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("")]
    public void ValuesAreTheSameTextUnderEveryCulture(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            new DefinitionInfo<double>("Number").ConvertToString(1.5).Should().Be("1.5");
            new DefinitionInfo<int>("Number").ConvertToString(-1).Should().Be("-1");
            new DefinitionInfo<DateTime>("Date").ConvertToString(new DateTime(2026, 12, 31, 13, 0, 0)).Should().Be("12/31/2026 13:00:00");
            new DefinitionInfo<bool>("Flag").ConvertToString(true).Should().Be("True");
            new DefinitionInfo<string>("Text").ConvertToString(null).Should().BeNull();
        }
        catch (CultureNotFoundException)
        {
            Assert.Skip($"This computer has no culture '{culture}'");
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
