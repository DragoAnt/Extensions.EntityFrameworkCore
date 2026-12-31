using DragoAnt.EntityFrameworkCore.EntityConventions;
using DragoAnt.EntityFrameworkCore.EntityConventions.TriggerBased.SqlServer;

namespace DragoAnt.EntityFrameworkCore.Tests.OtherComputers;

/// <summary>Both wait for a decision, because UTC changes the values that new rows get: run them with "-explicit only".</summary>
public class AuditTimeTests
{
    [Fact(Explicit = true)]
    public void CreatedIsUtc()
    {
        var created = (DateTime)new CreateAuditedEntityValueGenerator().Next(null!)!;

        created.Kind.Should().Be(DateTimeKind.Utc, "the clock said {0:O}, UTC is {1:O}", created, DateTime.UtcNow);
    }

    [Fact(Explicit = true)]
    public void DeletedIsUtc()
    {
        using var context = new TriggersDbContext();

        Computer.Sql(context, new ConventionsStaticMigrationSqlServer(context).GetApplyOperations())
            .Should().Contain("SET Deleted = SYSUTCDATETIME()");
    }
}
