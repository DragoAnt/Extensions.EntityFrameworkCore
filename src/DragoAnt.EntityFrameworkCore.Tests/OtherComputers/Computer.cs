using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using DragoAnt.EntityFrameworkCore.StaticMigrations.StaticMigrations;
using DragoAnt.Shared.Resources;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace DragoAnt.EntityFrameworkCore.Tests.OtherComputers;

/// <summary>
/// Pretends to be another computer: its culture, its UI language, the line ends of its checkout.
/// </summary>
public static class Computer
{
    public static T Under<T>(string culture, Func<T> func) => Under(culture, culture, func);

    public static T Under<T>(string culture, string uiCulture, Func<T> func)
    {
        var (before, beforeUI) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = Get(culture);
            CultureInfo.CurrentUICulture = Get(uiCulture);
            return func();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (before, beforeUI);
        }
    }

    /// <summary>In invariant mode (an Alpine image) no other culture exists.</summary>
    private static CultureInfo Get(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            Assert.Skip($"This computer has no culture '{name}'");
            throw;
        }
    }

    /// <summary>The hash that the package wrote before line ends were ignored: SHA-256 of the bytes in the assembly.</summary>
    public static byte[] FormerFileHash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    public static ResFile File(string text) => ResFile.Absolute("script.sql", new AssemblyWithOneFile(Encoding.UTF8.GetBytes(text)));

    public static string Sql(Microsoft.EntityFrameworkCore.DbContext context, IEnumerable<MigrationOperation> operations)
        => string.Join("\n", context.GetService<IMigrationsSqlGenerator>().Generate(operations.ToList()).Select(c => c.CommandText));

    /// <summary>One line per operation, for messages that say what a user sees.</summary>
    public static string Describe(MigrationOperation operation) => operation switch
    {
        SqlOperation sql => sql.Sql.Split('\n').Select(l => l.Trim()).First(l => l.Length > 0 && !l.StartsWith("--", StringComparison.Ordinal)),
        CreateTableOperation table => $"CREATE TABLE {table.Schema}.{table.Name}",
        InsertDataOperation insert => $"INSERT {insert.Values.GetLength(0)} rows INTO {insert.Schema}.{insert.Table}",
        AddForeignKeyOperation key => $"ADD FOREIGN KEY {key.Name}",
        _ => operation.GetType().Name
    };

    private sealed class AssemblyWithOneFile(byte[] file) : Assembly
    {
        public override AssemblyName GetName() => new("AssemblyWithOneFile");
        public override string[] GetManifestResourceNames() => ["script.sql"];
        public override ManifestResourceInfo GetManifestResourceInfo(string resourceName) => new(null, null, ResourceLocation.Embedded);
        public override Stream GetManifestResourceStream(string name) => new MemoryStream(file);
    }
}

/// <summary>The table __StaticMigrationsHistory in memory.</summary>
internal sealed class HistoryInMemory(params StaticMigrationHistoryRow[] rows) : IStaticMigrationHistoryRepository
{
    public IReadOnlyList<StaticMigrationHistoryRow> GetAppliedMigrations() => rows;

    public Task<IReadOnlyList<StaticMigrationHistoryRow>> GetAppliedMigrationsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(GetAppliedMigrations());

    public string GetInsertScript(StaticMigrationHistoryRow row) => $"INSERT history {row.Name}";
    public string GetDeleteScript(StaticMigrationHistoryRow row) => $"DELETE history {row.Name}";
    public bool Exists() => true;
    public Task<bool> ExistsAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    public string GetCreateIfNotExistsScript() => "CREATE history";
}
