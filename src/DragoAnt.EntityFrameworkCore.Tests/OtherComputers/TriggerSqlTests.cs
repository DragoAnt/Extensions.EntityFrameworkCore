using DragoAnt.EntityFrameworkCore.EntityConventions.TriggerBased.SqlServer;

namespace DragoAnt.EntityFrameworkCore.Tests.OtherComputers;

public class TriggerSqlTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("tr-TR")]
    [InlineData("")]
    public void CultureDoesNotChangeTheOrderOfTriggersAndColumns(string culture)
    {
        using var context = new TriggersDbContext();

        var sql = Computer.Under(culture, () => Computer.Sql(context, new ConventionsStaticMigrationSqlServer(context).GetApplyOperations()));

        Positions(sql, "[IPAddress_AfterUpdate", "[Id_AfterUpdate", "[İd_AfterUpdate").Should().BeInAscendingOrder().And.NotContain(-1);
        Positions(sql, "[IPAddress] = getdate()", "[Id] = getdate()", "[İd] = getdate()").Should().BeInAscendingOrder().And.NotContain(-1);
    }

    /// <summary>The value that every version so far has stored for this model. The order of the triggers was never part of it.</summary>
    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("tr-TR")]
    [InlineData("")]
    public void TheStoredHashStaysAsItWas(string culture)
    {
        using var context = new TriggersDbContext();

        Computer.Under(culture, () => Convert.ToHexString(new ConventionsStaticMigrationSqlServer(context).GetHash()))
            .Should().Be("A5DF26476824A7B8A815229A233D0DAD09936FF83543B1D92CB0F1565D9A398E");
    }

    /// <summary>
    /// Waits for a decision, because it changes stored hashes: the JSON behind the hash holds only the number of operations,
    /// not their SQL. So a package with other triggers does not replace the triggers of a database.
    /// </summary>
    [Fact(Explicit = true)]
    public void OtherTriggersHaveAnotherHash()
    {
        using var context = new TriggersDbContext();
        using var other = new OtherTriggersDbContext();

        new ConventionsStaticMigrationSqlServer(other).GetHash().Should().NotEqual(new ConventionsStaticMigrationSqlServer(context).GetHash());
    }

    private static int[] Positions(string sql, params string[] parts) => parts.Select(p => sql.IndexOf(p, StringComparison.Ordinal)).ToArray();
}
