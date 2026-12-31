using Microsoft.EntityFrameworkCore.Migrations.Operations;
using DragoAnt.Shared.Resources;
using DragoAnt.StaticMigrations;

namespace DragoAnt.EntityFrameworkCore.StaticMigrations;

public sealed class ResStaticSqlMigration : StaticMigration, IStaticSqlMigration, IFormerHashes
{
    private readonly ResFile? _applyResFile;
    private readonly ResFile? _revertResFile;

    public ResStaticSqlMigration(ResFile? applyResFile, ResFile? revertResFile)
    {
        if (applyResFile is null && revertResFile is null)
        {
            throw new ArgumentNullException(nameof(applyResFile));
        }
        _applyResFile = applyResFile;
        _revertResFile = revertResFile;
    }

    protected override byte[] GetHashInternal() => SqlFileHash.Compute((_applyResFile ?? _revertResFile)!);

    /// <inheritdoc />
    IEnumerable<byte[]> IFormerHashes.GetFormerHashes() => SqlFileHash.ComputeFormer((_applyResFile ?? _revertResFile)!);

    /// <inheritdoc />
    public IEnumerable<MigrationOperation> GetRevertOperations()
    {
        if (_revertResFile == null)
        {
            yield break;
        }
        var sql = _revertResFile.Read();
        yield return new SqlOperation { Sql = sql, SuppressTransaction = false };
    }

    /// <inheritdoc />
    public IEnumerable<MigrationOperation> GetApplyOperations()
    {
        if (_applyResFile == null)
        {
            yield break;
        }
        var sql = _applyResFile.Read();
        yield return new SqlOperation { Sql = sql, SuppressTransaction = false };
    }
}