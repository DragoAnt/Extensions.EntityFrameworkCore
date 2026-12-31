using DragoAnt.EntityFrameworkCore.EntityConventions.TriggerBased.SqlServer;
using DragoAnt.EntityFrameworkCore.SqlServer;
using DragoAnt.EntityFrameworkCore.StaticMigrations;
using DragoAnt.EntityFrameworkCore.StaticMigrations.Enums;
using DragoAnt.EntityFrameworkCore.StaticMigrations.StaticMigrations;
using DragoAnt.StaticMigrations;
using System.Collections.Immutable;

namespace DragoAnt.EntityFrameworkCore.Tests.OtherComputers;

/// <summary>The hash of a static migration must not depend on the computer, and hashes that are stored already must stay valid.</summary>
public class StaticMigrationHashTests
{
    private const string Lf = "CREATE VIEW v AS\nSELECT 1 AS [Ä]\n";
    private const string CrLf = "CREATE VIEW v AS\r\nSELECT 1 AS [Ä]\r\n";
    private const string Mixed = "CREATE VIEW v AS\r\nSELECT 1 AS [Ä]\n";

    // What version 9.0.0 computed for EnumsDbContext, on net8.0 and net9.0. In invariant mode (Alpine) it sorted ordinally, as everybody does now.
    private const string InvariantMode = "3A12C0CBF0D676E6F6185EF1CEF64C9A3D3EA8B2F75F8D019D4DB4EA55BF8173";
    private const string EnUS = "284447E0BE824CC12809D04ED341708842895D8C12ABE0CDD5512759A505E6B8";
    private const string SvSE = "005DC429BEF29EBBD7309976A7B87B8FAA8F038A955CB5A4CD2E5BC71DBA57DA";
    private const string TrTR = "91380A8ED7010E06188CA0CE36C850E1BB22A1D4FCD79E6618B50203D11F09F6";
    private const string DeDE = "C107BDC91E4760B39E3BA279975B83B09953F531526BC14B778EF2EA2B496BC8";

    [Fact]
    public void SqlFile_LineEndsDoNotChangeTheHash()
    {
        var hashes = new[] { Lf, CrLf, Mixed }.Select(text => Hex(new ResStaticSqlMigration(Computer.File(text), null).GetHash()));

        hashes.Distinct().Should().HaveCount(1);
    }

    [Fact]
    public void InitialSqlFile_LineEndsDoNotChangeTheHash()
    {
        var hashes = new[] { Lf, CrLf, Mixed }.Select(text => Hex(new InitResStaticSqlMigration(Computer.File(text), false).GetHash()));

        hashes.Distinct().Should().HaveCount(1);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("tr-TR")]
    [InlineData("")]
    public void EnumTables_CultureDoesNotChangeTheHash(string culture)
        => Computer.Under(culture, EnumHash).Should().Be(InvariantMode);

    /// <summary>The hash that the former package stored on this computer, or on one with the usual order.</summary>
    [Theory]
    [InlineData("en-US", "en-US", EnUS)]
    [InlineData("sv-SE", "sv-SE", SvSE)]
    [InlineData("tr-TR", "tr-TR", TrTR)]
    [InlineData("de-DE", "de-DE", DeDE)]
    [InlineData("sv-SE", "sv-SE", EnUS)]
    [InlineData("en-US", "de-DE", InvariantMode)]
    public void EnumTables_DoNotRunAgain_WhenTheFormerPackageStoredTheHash(string culture, string uiCulture, string stored)
        => Computer.Under(culture, uiCulture, () => RunWithEnumHash(stored)).Should().BeEmpty();

    /// <summary>The limit: the former hash of a computer with an unusual order is not known elsewhere, so it runs one last time.</summary>
    [Fact]
    public void EnumTables_RunOnce_WhenTheFormerPackageRanUnderAnotherUnusualCulture()
    {
        Computer.Under("en-US", () => RunWithEnumHash(TrTR)).Should().Contain("CREATE TABLE enum.Id");
        Computer.Under("tr-TR", () => RunWithEnumHash(InvariantMode)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("tr-TR")]
    [InlineData("")]
    public void EnumTables_CultureDoesNotChangeTheNames(string culture)
        => Computer.Under(culture, () => EnumTable.Create<Access>().Rows.Select(r => r.Name)).Should()
            .Equal("IPAddress", "IPAddress, Id", "IPAddress, Id, İd", "IPAddress, İd", "Id", "Id, İd", "İd");

    [Fact]
    public void EnumTables_CultureDoesNotChangeTheSql()
    {
        using var context = new EnumsDbContext();
        string Sql() => Computer.Sql(context, new EnumsStaticMigrationSqlServer(context).GetApplyOperations());

        Computer.Under("tr-TR", Sql).Should().Be(Computer.Under("en-US", Sql));
    }

    [Fact]
    public void EnumTables_UILanguageDoesNotChangeTheHash()
        => Computer.Under("en-US", "de-DE", EnumHash).Should().Be(Computer.Under("en-US", "en-US", EnumHash));

    [Fact]
    public void EnumTables_UILanguageDoesNotChangeTheText()
        => Computer.Under("en-US", "de-DE", () => EnumTable.Create<Place>().Rows[0].DisplayName).Should().Be("Warehouse");

    /// <summary>The message of the red test is the list of what a user sees after a change of the computer.</summary>
    [Theory]
    [InlineData(Lf, CrLf)]
    [InlineData(CrLf, Lf)]
    public void NothingRunsAgain_WhenAnotherComputerMigratedWithTheFormerPackage(string here, string there)
    {
        using var enums = new EnumsDbContext();
        using var triggers = new TriggersDbContext();

        var ran = Run(enums, triggers, here,
            Row("InitDB", Computer.FormerFileHash(there)),
            Row("View", Computer.FormerFileHash(there)),
            Row("#Enums", new EnumsStaticMigrationSqlServer(enums).GetHash()),
            Row("#Conventions", new ConventionsStaticMigrationSqlServer(triggers).GetHash()));

        Assert.True(ran.Count == 0, "Runs again:\n" + string.Join("\n", ran));
    }

    [Fact]
    public void EverythingRunsAgain_WhenAFileReallyChanged()
    {
        using var enums = new EnumsDbContext();
        using var triggers = new TriggersDbContext();

        Run(enums, triggers, Lf,
                Row("InitDB", Computer.FormerFileHash(Lf)),
                Row("View", Computer.FormerFileHash("CREATE VIEW v AS\nSELECT 2 AS [Ä]\n")),
                Row("#Enums", new EnumsStaticMigrationSqlServer(enums).GetHash()),
                Row("#Conventions", new ConventionsStaticMigrationSqlServer(triggers).GetHash()))
            .Should().Contain(["DROP VIEW v", "CREATE VIEW v AS", "CREATE TABLE enum.Id", "INSERT history View"]);
    }

    private static List<string> RunWithEnumHash(string stored)
    {
        using var enums = new EnumsDbContext();
        using var triggers = new TriggersDbContext();

        return Run(enums, triggers, Lf,
            Row("InitDB", Computer.FormerFileHash(Lf)),
            Row("View", Computer.FormerFileHash(Lf)),
            Row("#Enums", Convert.FromHexString(stored)),
            Row("#Conventions", new ConventionsStaticMigrationSqlServer(triggers).GetHash()));
    }

    private static List<string> Run(EnumsDbContext enums, TriggersDbContext triggers, string file, params StaticMigrationHistoryRow[] history)
    {
        var migrations = new StaticMigrationCollection<IStaticSqlMigration, Microsoft.EntityFrameworkCore.DbContext>();
        migrations.Add("InitDB", _ => new InitResStaticSqlMigration(Computer.File(file), true));
        migrations.Add("#Enums", _ => new EnumsStaticMigrationSqlServer(enums));
        migrations.Add("View", _ => new ResStaticSqlMigration(Computer.File(file), Computer.File("DROP VIEW v")));
        migrations.Add("#Conventions", _ => new ConventionsStaticMigrationSqlServer(triggers));
        var service = new StaticMigrationsService(new HistoryInMemory(history), new CurrentDbContextMock(), migrations);

        return service.GetInitialOperations(DateTime.UnixEpoch, ImmutableHashSet<string>.Empty, false)
            .Concat(service.GetRevertOperations(DateTime.UnixEpoch, ImmutableHashSet<string>.Empty, false))
            .Concat(service.GetApplyOperations(DateTime.UnixEpoch, ImmutableHashSet<string>.Empty, false))
            .Select(Computer.Describe)
            .ToList();
    }

    private static StaticMigrationHistoryRow Row(string name, byte[] hash) => new(name, hash, DateTime.UnixEpoch);

    private static string EnumHash()
    {
        using var context = new EnumsDbContext();
        return Hex(new EnumsStaticMigrationSqlServer(context).GetHash());
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash);
}
