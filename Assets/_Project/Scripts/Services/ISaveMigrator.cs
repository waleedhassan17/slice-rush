using SliceRush.Data;

namespace SliceRush.Services
{
    /// <summary>Upgrades data written by an older version of the game.</summary>
    public interface ISaveMigrator
    {
        /// <summary>
        /// Returns <paramref name="data"/> upgraded from <paramref name="fromVersion"/> to
        /// <see cref="SaveData.CurrentVersion"/>. Called only when the file is older.
        /// </summary>
        SaveData Migrate(SaveData data, int fromVersion);
    }
}
