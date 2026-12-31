using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DragoAnt.EntityFrameworkCore.EntityConventions;
using DragoAnt.EntityFrameworkCore.StaticMigrations.Enums;
using Microsoft.EntityFrameworkCore;

namespace DragoAnt.EntityFrameworkCore.Tests.OtherComputers;

// The names sort in another order under en-US, sv-SE, tr-TR and in invariant mode.

[Flags]
[EnumTable("Id")]
public enum Access
{
    Id = 1,
    IPAddress = 2,
    İd = 4
}

[EnumTable("IPAddress")]
public enum Place
{
    [Display(Name = nameof(PlaceTexts.Warehouse), ResourceType = typeof(PlaceTexts))]
    Warehouse = 1
}

[EnumTable("İd")]
public enum Kind
{
    One = 1
}

[EnumTable("Ägare")]
public enum Owner
{
    One = 1
}

[EnumTable("Zon")]
public enum Zone
{
    One = 1
}

/// <summary>What a designer file of a .resx does: the text of the current UI language.</summary>
public static class PlaceTexts
{
    public static string Warehouse => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "Lager" : "Warehouse";
}

public sealed class Host
{
    public int Key { get; set; }
    public Access Id { get; set; }
    public Access IPAddress { get; set; }
    public Access İd { get; set; }
    public Place Place { get; set; }
    public Kind Kind { get; set; }
    public Owner Owner { get; set; }
    public Zone Zone { get; set; }
}

public sealed class EnumsDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlServer("Server=none");

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Host>().HasKey(h => h.Key);
}

public class TriggersDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    protected virtual string Now => "getdate()";

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlServer("Server=none");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var name in new[] { "Id", "IPAddress", "İd" })
        {
            modelBuilder.Entity(name, entity =>
            {
                entity.ToTable(name);
                entity.Property<int>("Key");
                entity.HasKey("Key");
                entity.HasAnnotation(ConventionsAnnotationNames.SoftDelete, true);
                foreach (var column in new[] { "Id", "IPAddress", "İd" })
                {
                    entity.Property<DateTime>(column).HasAnnotation(ConventionsAnnotationNames.ColumnTriggerUpdate, Now);
                }
            });
        }
    }
}

/// <summary>The same model, but every trigger has other SQL.</summary>
public sealed class OtherTriggersDbContext : TriggersDbContext
{
    protected override string Now => "sysutcdatetime()";
}
