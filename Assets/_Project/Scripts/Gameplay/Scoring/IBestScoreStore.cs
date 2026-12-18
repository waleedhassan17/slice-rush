using SliceRush.Core;

namespace SliceRush.Gameplay
{
    /// <summary>Where the best score of each mode is kept.</summary>
    public interface IBestScoreStore
    {
        /// <summary>The best score of a mode, 0 if there is none.</summary>
        int GetBest(GameMode mode);

        /// <summary>Keeps a new best score and writes it to storage.</summary>
        void SetBest(GameMode mode, int score);
    }

    /// <summary>A store that keeps the scores in memory. Used when there is no save service, and by tests.</summary>
    public sealed class InMemoryBestScoreStore : IBestScoreStore
    {
        private readonly int[] _scores = new int[Data.SaveData.BestScoreSlots];

        /// <inheritdoc />
        public int GetBest(GameMode mode)
        {
            int index = (int)mode;
            return index >= 0 && index < _scores.Length ? _scores[index] : 0;
        }

        /// <inheritdoc />
        public void SetBest(GameMode mode, int score)
        {
            int index = (int)mode;
            if (index >= 0 && index < _scores.Length)
            {
                _scores[index] = score;
            }
        }
    }
}
