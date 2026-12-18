using SliceRush.Core;
using SliceRush.Services;

namespace SliceRush.Gameplay
{
    /// <summary>Keeps the best scores in the player's save file, through <see cref="ISaveService"/>.</summary>
    public sealed class SaveBestScoreStore : IBestScoreStore
    {
        private readonly ISaveService _save;

        /// <summary>Creates the store.</summary>
        /// <param name="save">The save service to read and write.</param>
        public SaveBestScoreStore(ISaveService save)
        {
            _save = save ?? throw new System.ArgumentNullException(nameof(save));
        }

        /// <inheritdoc />
        public int GetBest(GameMode mode)
        {
            return _save.Current.GetBestScore(mode);
        }

        /// <inheritdoc />
        public void SetBest(GameMode mode, int score)
        {
            _save.Current.SetBestScore(mode, score);
            _save.Save();
        }
    }
}
