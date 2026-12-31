using System.Globalization;

namespace DragoAnt.EntityFrameworkCore.StaticMigrations.Enums;

/// <summary>
/// How the names of enum tables are sorted, and the language of their display names and descriptions.
/// </summary>
internal sealed record EnumTextRules(StringComparer Names, CultureInfo Language)
{
    /// <summary>The same on every computer.</summary>
    public static EnumTextRules Default { get; } = new(StringComparer.Ordinal, CultureInfo.InvariantCulture);

    /// <summary>
    /// What versions up to 9.0.0 did: they took both from the computer. Those of other computers can only be guessed,
    /// so this has the ones of this computer and the usual ones.
    /// </summary>
    public static IEnumerable<EnumTextRules> Former
        => from names in new[] { StringComparer.CurrentCulture, StringComparer.InvariantCulture, StringComparer.Ordinal }
            from language in new[] { CultureInfo.CurrentUICulture, CultureInfo.InvariantCulture }
            select new EnumTextRules(names, language);

    public T InLanguage<T>(Func<T> read)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = Language;
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
