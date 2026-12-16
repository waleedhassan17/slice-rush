using System.Collections.Generic;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Shows where launches will go. Draws as Gizmos, so switch Gizmos on in the Game view: the area a launch
    /// must stay in, the band the peaks fall in, and for every fruit in play its whole predicted arc, its peak
    /// and its size. A small magenta square marks where the prediction says the fruit should be right now:
    /// it should always sit inside the fruit. The debug flag is this component's checkbox. While it is off,
    /// nothing here runs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LaunchDebugDraw : MonoBehaviour
    {
        private const int ArcSegments = 24;
        private const float PeakMarkerRadius = 0.08f;
        private const float PredictionMarkerSize = 0.12f;
        private const int LinesOfTextPerScreen = 24;
        private const int FirstTextLine = 4;

        private static readonly Color BoundsColor = new Color(0.3f, 1f, 0.4f);
        private static readonly Color BandColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color ArcColor = new Color(0.2f, 0.9f, 1f);
        private static readonly Color BodyColor = new Color(1f, 0.25f, 0.2f);
        private static readonly Color PredictionColor = new Color(1f, 0.2f, 1f);

        [SerializeField] private CameraBounds _cameraBounds;
        [SerializeField] private LaunchSettings _launchSettings;
        [SerializeField] private GameplayClock _clock;

        private ISpawner _spawner;
        private GUIStyle _style;

        private void Awake()
        {
            _spawner = GetComponent<ISpawner>();
        }

        private void OnDrawGizmos()
        {
            // The camera bounds are only worked out once the game runs.
            if (!Application.isPlaying || !isActiveAndEnabled || _cameraBounds == null || _launchSettings == null)
            {
                return;
            }

            DrawBoundsAndBand();
            if (_spawner != null)
            {
                DrawLaunched();
            }
        }

        private void OnGUI()
        {
            if (_spawner == null)
            {
                return;
            }

            int lineHeight = Screen.height / LinesOfTextPerScreen;
            _style ??= new GUIStyle(GUI.skin.label);
            _style.fontSize = lineHeight * 2 / 3;

            var area = new Rect(lineHeight, lineHeight * FirstTextLine, Screen.width, lineHeight * 3f);
            float scale = _clock != null ? _clock.Scale : 1f;
            GUI.Label(
                area,
                $"Fruit in play: {_spawner.ActiveCount}  Spawning: {(_spawner.IsSpawning ? "yes" : "no")}\n"
                + $"Gameplay speed: {scale:0.00}",
                _style);
        }

        private void DrawBoundsAndBand()
        {
            Rect safe = _cameraBounds.Safe;
            Rect visible = _cameraBounds.Visible;

            Gizmos.color = BoundsColor;
            Gizmos.DrawWireCube(new Vector3(safe.center.x, visible.center.y, 0f), new Vector3(safe.width, visible.height, 0f));

            LaunchTuning tuning = _launchSettings.Tuning;
            Gizmos.color = BandColor;
            DrawHorizontalLine(safe, visible.yMin + (tuning.MinApexFraction * visible.height));
            DrawHorizontalLine(safe, visible.yMin + (tuning.MaxApexFraction * visible.height));
        }

        private void DrawLaunched()
        {
            float bottom = _cameraBounds.Visible.yMin;
            IReadOnlyList<Launchable> launched = _spawner.Active;
            for (int i = 0; i < launched.Count; i++)
            {
                Launchable item = launched[i];
                if (!item.IsLaunched)
                {
                    continue;
                }

                DrawArc(item, bottom);
                Gizmos.color = BodyColor;
                Gizmos.DrawWireSphere(item.Position, item.Radius);

                Gizmos.color = PredictionColor;
                Gizmos.DrawCube(item.PredictPosition(item.Age), Vector3.one * PredictionMarkerSize);
            }
        }

        private static void DrawArc(Launchable item, float bottom)
        {
            // From the launch until it is back below the bottom edge.
            float end = Ballistics.TimeToFallTo(
                item.LaunchPosition.y, item.LaunchVelocity.y, item.Gravity, bottom - item.Radius);

            Gizmos.color = ArcColor;
            Vector2 previous = item.LaunchPosition;
            for (int s = 1; s <= ArcSegments; s++)
            {
                Vector2 next = item.PredictPosition(end * s / ArcSegments);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            Gizmos.DrawWireSphere(item.PredictPosition(Ballistics.TimeToApex(item.LaunchVelocity.y, item.Gravity)), PeakMarkerRadius);
        }

        private static void DrawHorizontalLine(Rect across, float y)
        {
            Gizmos.DrawLine(new Vector3(across.xMin, y, 0f), new Vector3(across.xMax, y, 0f));
        }
    }
}
