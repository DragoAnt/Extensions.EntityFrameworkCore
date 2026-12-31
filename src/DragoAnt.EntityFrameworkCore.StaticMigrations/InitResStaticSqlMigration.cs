using Microsoft.EntityFrameworkCore.Migrations.Operations;
using DragoAnt.Shared.Resources;
using DragoAnt.StaticMigrations;

namespace DragoAnt.EntityFrameworkCore.StaticMigrations;

public sealed class InitResStaticSqlMigration : StaticMigration, IStaticSqlMigration, IFormerHashes
{
    private readonly ResFile _resFile;
    private readonly bool _suppressTransaction;

    public InitResStaticSqlMigration(ResFile resFile, bool suppressTransaction)
    {
        _resFile = resFile ?? throw new ArgumentNullException(nameof(resFile));
        _suppressTransaction = suppressTransaction;
    }

    /// <inheritdoc />
    public bool IsInitialMigration => true;
        
    protected override byte[] GetHashInternal() => SqlFileHash.Compute(_resFile);

    /// <inheritdoc />
    IEnumerable<byte[]> IFormerHashes.GetFormerHashes() => SqlFileHash.ComputeFormer(_resFile);

    /// <inheritdoc />
    public IEnumerable<MigrationOperation> GetRevertOperations()
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public IEnumerable<MigrationOperation> GetApplyOperations()
    {
        var sql = _resFile.Read();
        yield return new SqlOperation { Sql = sql, SuppressTransaction = _suppressTransaction };
    }
}