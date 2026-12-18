using SliceRush.Data;

namespace SliceRush.Services
{
    /// <summary>The game's own migrations, applied one version at a time.</summary>
    public sealed class SaveMigrator : ISaveMigrator
    {
        /// <inheritdoc />
        public SaveData Migrate(SaveData data, int fromVersion)
        {
            for (int version = fromVersion; version < SaveData.CurrentVersion; version++)
            {
                switch (version)
                {
                    case 0:
                        // Version 1 is the first released format, so there is nothing to convert.
                        break;
                    case 1:
                        // Version 2 added the best score of each mode. An old file has none: start them at 0.
                        data.EnsureBestScores();
                        break;
                }
            }

            return data;
        }
    }
}
