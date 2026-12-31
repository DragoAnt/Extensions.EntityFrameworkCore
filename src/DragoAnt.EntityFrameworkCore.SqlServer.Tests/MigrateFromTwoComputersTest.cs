using DragoAnt.EntityFrameworkCore.DependencyInjection;
using DragoAnt.EntityFrameworkCore.StaticMigrations;
using DragoAnt.EntityFrameworkCore.Tests.OtherComputers;
using Microsoft.EntityFrameworkCore;

namespace DragoAnt.EntityFrameworkCore.SqlServer.Tests;

/// <summary>One database, migrated from Windows and Linux in turn. The script counts its own runs.</summary>
public class MigrateFromTwoComputersTest : TestBase
{
    private const string Linux = "IF OBJECT_ID('dbo.Runs') IS NULL CREATE TABLE dbo.Runs (Number int IDENTITY)\nGO\nINSERT INTO dbo.Runs DEFAULT VALUES\n";
    private static readonly string Windows = Linux.Replace("\n", "\r\n", StringComparison.Ordinal);

    [Fact]
    public async Task TheScriptRunsOnce()
    {
        var connectionString = GetConnectionString(GenerateUniqueDbName());
        try
        {
            (await Migrate(connectionString, Windows)).Should().Be(1);
            (await Migrate(connectionString, Linux)).Should().Be(1);

            // What the former package stored on Windows.
            await using (var context = Context(connectionString, Linux))
            {
                await context.Database.ExecuteSqlAsync($"UPDATE dbo.__StaticMigrationsHistory SET Hash = {Computer.FormerFileHash(Windows)} WHERE Name = 'Count'");
            }
            (await Migrate(connectionString, Linux)).Should().Be(1);
            (await Migrate(connectionString, Windows)).Should().Be(1);

            (await Migrate(connectionString, Linux + "-- changed\n")).Should().Be(2);
        }
        finally
        {
            await using var context = Context(connectionString, Linux);
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<int> Migrate(string connectionString, string file)
    {
        await using var context = Context(connectionString, file);
        await context.Database.MigrateAsync();
        return await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.Runs").SingleAsync();
    }

    private static EmptyDbContext Context(string connectionString, string file)
    {
        var builder = new DbContextOptionsBuilder<EmptyDbContext>();
        builder.UseSqlServer(connectionString);
        builder.UseStaticMigrationsSqlServer(b => b.AddStaticSqlFactory("Count", _ => new ResStaticSqlMigration(Computer.File(file), null)));
        return new EmptyDbContext(builder.Options);
    }

    private sealed class EmptyDbContext(DbContextOptions<EmptyDbContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);
}
