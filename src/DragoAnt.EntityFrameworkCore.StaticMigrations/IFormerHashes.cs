namespace DragoAnt.EntityFrameworkCore.StaticMigrations;

/// <summary>
/// A static migration whose hash depended on the computer in versions up to 9.0.0.
/// </summary>
internal interface IFormerHashes
{
    /// <summary>
    /// The hashes that those versions can have stored for the same content. A database that holds one of them is up to date.
    /// </summary>
    IEnumerable<byte[]> GetFormerHashes();
}
