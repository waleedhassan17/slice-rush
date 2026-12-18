using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// Everything that makes one kind of fruit what it is: its name, its look whole and cut, its juice, its size,
    /// how often it is launched and how it flies. The one Fruit prefab is set up from this when a fruit is launched.
    /// </summary>
    [CreateAssetMenu(fileName = "Fruit", menuName = "Slice Rush/Fruit Data")]
    public sealed class FruitData : ScriptableObject
    {
        [Header("Who")]
        [Tooltip("A short unique name used in code and saves, for example 'apple'. Lower case, no spaces.")]
        [SerializeField] private string _id = "fruit";

        [SerializeField] private string _displayName = "Fruit";

        [SerializeField] private FruitBehaviour _behaviour = FruitBehaviour.Normal;

        [Header("Look")]
        [Tooltip("The whole fruit. Its cut plane is where local Y is 0, and its stem, if any, is on +Y.")]
        [SerializeField] private Mesh _wholeMesh;

        [Tooltip("The half on the +Y side of the cut. The cut face is its last submesh.")]
        [SerializeField] private Mesh _leftHalfMesh;

        [Tooltip("The half on the -Y side of the cut. The cut face is its last submesh.")]
        [SerializeField] private Mesh _rightHalfMesh;

        [SerializeField] private Material _skinMaterial;

        [Tooltip("For the cut face. It is the last material of each half.")]
        [SerializeField] private Material _fleshMaterial;

        [Header("Juice")]
        [SerializeField] private Color _juiceColor = new Color(1f, 0.55f, 0.1f);

        [Tooltip("How much juice a cut makes. 1 is the usual amount for a fruit of the reference size.")]
        [SerializeField, Min(0f)] private float _juiceAmount = 1f;

        [Tooltip("The stain left on the background. It is tinted with the juice colour, so it should be white.")]
        [SerializeField] private Sprite _splatterSprite;

        [Header("Play")]
        [SerializeField, Min(0)] private int _basePoints = 1;

        [Tooltip("Half the size of the fruit at scale 1, in world units. A swipe has to come this close to cut it.")]
        [SerializeField, Min(0.01f)] private float _radius = 0.5f;

        [Tooltip("The smallest and largest size, as a multiple of the radius, picked at random for each launch.")]
        [SerializeField] private Vector2 _scaleRange = new Vector2(0.9f, 1.15f);

        [Tooltip("How likely it is to be picked, compared with the other fruit. Above zero.")]
        [SerializeField] private float _spawnWeight = 1f;

        [Tooltip("Above 1 flies faster, below 1 floats. The arc keeps the same shape, so it still fits the screen.")]
        [SerializeField] private float _launchSpeedMultiplier = 1f;

        [Tooltip("The slowest and fastest spin, in degrees a second. The direction is picked at random.")]
        [SerializeField] private Vector2 _spinRange = new Vector2(90f, 360f);

        [Tooltip("Names the sound played when it is cut. Nothing uses it before the audio system exists.")]
        [SerializeField] private string _sliceSoundKey = string.Empty;

        /// <summary>The short unique name.</summary>
        public string Id => _id;

        /// <summary>The name shown to the player.</summary>
        public string DisplayName => _displayName;

        /// <summary>What cutting it does.</summary>
        public FruitBehaviour Behaviour => _behaviour;

        /// <summary>The whole fruit.</summary>
        public Mesh WholeMesh => _wholeMesh;

        /// <summary>The half on the +Y side of the cut.</summary>
        public Mesh LeftHalfMesh => _leftHalfMesh;

        /// <summary>The half on the -Y side of the cut.</summary>
        public Mesh RightHalfMesh => _rightHalfMesh;

        /// <summary>The material of the skin.</summary>
        public Material SkinMaterial => _skinMaterial;

        /// <summary>The material of the cut face.</summary>
        public Material FleshMaterial => _fleshMaterial;

        /// <summary>The colour of the juice and the stain.</summary>
        public Color JuiceColor => _juiceColor;

        /// <summary>How much juice a cut makes.</summary>
        public float JuiceAmount => _juiceAmount;

        /// <summary>The stain left on the background.</summary>
        public Sprite SplatterSprite => _splatterSprite;

        /// <summary>The points for a cut.</summary>
        public int BasePoints => _basePoints;

        /// <summary>Half the fruit's size at scale 1, in world units.</summary>
        public float Radius => _radius;

        /// <summary>The smallest (x) and largest (y) size multiple.</summary>
        public Vector2 ScaleRange => _scaleRange;

        /// <summary>How likely it is to be picked.</summary>
        public float SpawnWeight => _spawnWeight;

        /// <summary>How much faster than usual it flies.</summary>
        public float LaunchSpeedMultiplier => _launchSpeedMultiplier;

        /// <summary>The slowest (x) and fastest (y) spin, in degrees a second.</summary>
        public Vector2 SpinRange => _spinRange;

        /// <summary>Names the sound played when it is cut.</summary>
        public string SliceSoundKey => _sliceSoundKey;

        /// <summary>
        /// Adds a line to <paramref name="problems"/> for each thing wrong with this fruit. Whoever calls it says
        /// where the fruit is, for example "Entry 3".
        /// </summary>
        /// <param name="problems">Where the lines are added.</param>
        /// <param name="where">What to call the fruit in them.</param>
        public void CollectProblems(System.Collections.Generic.List<string> problems, string where)
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                problems.Add($"{where}: the id is empty.");
            }

            if (_wholeMesh == null)
            {
                problems.Add($"{where}: the whole mesh is not assigned.");
            }

            // A bomb is never cut in two, so it needs no halves and no flesh.
            bool needsHalves = _behaviour != FruitBehaviour.Bomb;
            if (needsHalves && _leftHalfMesh == null)
            {
                problems.Add($"{where}: the left half mesh is not assigned.");
            }

            if (needsHalves && _rightHalfMesh == null)
            {
                problems.Add($"{where}: the right half mesh is not assigned.");
            }

            if (_skinMaterial == null)
            {
                problems.Add($"{where}: the skin material is not assigned.");
            }

            if (needsHalves && _fleshMaterial == null)
            {
                problems.Add($"{where}: the flesh material is not assigned.");
            }

            if (!(_spawnWeight > 0f) || float.IsInfinity(_spawnWeight))
            {
                problems.Add($"{where}: the spawn weight is {_spawnWeight}. It must be above zero.");
            }

            if (!(_radius > 0f) || float.IsInfinity(_radius))
            {
                problems.Add($"{where}: the radius is {_radius}. It must be above zero.");
            }

            if (!(_scaleRange.x > 0f) || _scaleRange.y < _scaleRange.x)
            {
                problems.Add($"{where}: the scale range {_scaleRange} must start above zero and not go down.");
            }

            if (_spinRange.x < 0f || _spinRange.y < _spinRange.x)
            {
                problems.Add($"{where}: the spin range {_spinRange} must start at zero or more and not go down.");
            }

            if (!(_launchSpeedMultiplier > 0f) || float.IsInfinity(_launchSpeedMultiplier))
            {
                problems.Add($"{where}: the launch speed multiplier is {_launchSpeedMultiplier}. It must be above zero.");
            }
        }
    }
}
