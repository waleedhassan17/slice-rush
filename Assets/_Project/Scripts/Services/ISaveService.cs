using SliceRush.Data;

namespace SliceRush.Services
{
    /// <summary>Loads and stores the player's data.</summary>
    public interface ISaveService
    {
        /// <summary>The loaded data. Never null. Change it, then call <see cref="Save"/>.</summary>
        SaveData Current { get; }

        /// <summary>Reads the data from storage, or falls back to defaults if there is none or it is damaged.</summary>
        void Load();

        /// <summary>Writes <see cref="Current"/> to storage. Returns false if it could not be written.</summary>
        bool Save();
    }
}
