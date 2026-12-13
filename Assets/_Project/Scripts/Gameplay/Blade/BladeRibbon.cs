using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Builds the trail's triangles from the blade's recent points, curving smoothly through them.
    /// Each swipe becomes its own strip, so no triangle ever joins two touches. All buffers are
    /// created once.
    /// </summary>
    public sealed class BladeRibbon
    {
        /// <summary>
        /// How many pieces are drawn between two points. Without this, a fast arc shows its corners.
        /// </summary>
        public const int PiecesPerPoint = 4;

        // A strip needs two points, so a full buffer holds at most half as many strips. Each strip adds a
        // row for its last point and one for its rounded tip.
        private const int MaxStrips = BladePointBuffer.Capacity / 2;
        private const int MaxRows = (BladePointBuffer.Capacity * PiecesPerPoint) + (MaxStrips * 2);

        /// <summary>The most vertices a trail can have.</summary>
        public const int MaxVertices = MaxRows * 2;

        /// <summary>The most indices a trail can have.</summary>
        public const int MaxIndices = (MaxRows - 1) * 6;

        // Below this, two directions cancel out: the blade has turned straight back.
        private const float MinDirectionSqrLength = 0.0001f;

        // Limits how far a curve can swing out when the blade stops or turns suddenly, as a multiple of
        // the distance between the two points.
        private const float MaxTangentLength = 1.5f;

        // Rows closer together than this share of the trail's width would fold over each other and
        // sparkle, for example when the finger slows down.
        private const float MinRowSpacing = 0.15f;

        // One strip's points, newest first, with their age as a share of the trail's lifetime. The last
        // point may be the place where the trail fades out, so there can be one more than in the buffer.
        private readonly Vector2[] _points = new Vector2[BladePointBuffer.Capacity + 1];
        private readonly float[] _pointAges = new float[BladePointBuffer.Capacity + 1];
        private int _pointCount;

        // The same strip after curving.
        private readonly Vector2[] _positions = new Vector2[MaxRows];
        private readonly float[] _ages = new float[MaxRows];
        private int _rowCount;

        /// <summary>The vertices. Only the first <see cref="VertexCount"/> are in use.</summary>
        public BladeRibbonVertex[] Vertices { get; } = new BladeRibbonVertex[MaxVertices];

        /// <summary>The triangle indices. Only the first <see cref="IndexCount"/> are in use.</summary>
        public ushort[] Indices { get; } = new ushort[MaxIndices];

        /// <summary>How many vertices the last build made.</summary>
        public int VertexCount { get; private set; }

        /// <summary>How many indices the last build made.</summary>
        public int IndexCount { get; private set; }

        /// <summary>Rebuilds the trail.</summary>
        /// <param name="points">The blade's recent points.</param>
        /// <param name="now">The current time on the same clock as the points.</param>
        /// <param name="lifetime">Seconds until a point has faded away.</param>
        /// <param name="maxWidth">Width at the finger.</param>
        /// <param name="minWidth">Width at the tail.</param>
        /// <param name="gradient">Colour from the finger to the tail.</param>
        public void Build(
            BladePointBuffer points, double now, float lifetime, float maxWidth, float minWidth, Gradient gradient)
        {
            VertexCount = 0;
            IndexCount = 0;
            int next = 0;
            while (next < points.Count)
            {
                next = CollectStrip(points, next, now, lifetime);
                if (_pointCount > 1)
                {
                    CurveStrip(maxWidth * MinRowSpacing);
                    AddStrip(maxWidth, minWidth, gradient);
                }
            }
        }

        // Gathers the visible points of one swipe. Returns the index of the first point after them.
        private int CollectStrip(BladePointBuffer points, int first, double now, float lifetime)
        {
            _pointCount = 0;
            int swipeId = points[first].SwipeId;
            for (int i = first; i < points.Count; i++)
            {
                BladePoint point = points[i];
                if (point.SwipeId != swipeId)
                {
                    return i;
                }

                float age = Mathf.Max(0f, (float)((now - point.Time) / lifetime));
                if (age < 1f)
                {
                    AddPoint(point.Position, age);
                    continue;
                }

                if (_pointCount > 0)
                {
                    // End the strip where its age reaches the lifetime, so the tail shrinks smoothly
                    // instead of losing a whole piece at a time.
                    int last = _pointCount - 1;
                    float share = (1f - _pointAges[last]) / (age - _pointAges[last]);
                    AddPoint(Vector2.Lerp(_points[last], point.Position, share), 1f);
                }

                // Every older point has faded too.
                return points.Count;
            }

            return points.Count;
        }

        private void AddPoint(Vector2 position, float age)
        {
            _points[_pointCount] = position;
            _pointAges[_pointCount] = age;
            _pointCount++;
        }

        // Runs a cubic Hermite curve through the points, using the blade's velocity at each one.
        private void CurveStrip(float minSpacing)
        {
            _rowCount = 0;
            for (int i = 0; i < _pointCount - 1; i++)
            {
                Vector2 from = _points[i];
                Vector2 to = _points[i + 1];
                float ageStep = _pointAges[i + 1] - _pointAges[i];
                float limit = Vector2.Distance(from, to) * MaxTangentLength;
                Vector2 leaving = Vector2.ClampMagnitude(VelocityAt(i) * ageStep, limit);
                Vector2 arriving = Vector2.ClampMagnitude(VelocityAt(i + 1) * ageStep, limit);
                for (int piece = 0; piece < PiecesPerPoint; piece++)
                {
                    float t = piece / (float)PiecesPerPoint;
                    Vector2 position = Hermite(from, leaving, to, arriving, t);
                    if (_rowCount == 0 || Vector2.Distance(_positions[_rowCount - 1], position) >= minSpacing)
                    {
                        AddRow(position, _pointAges[i] + (ageStep * t));
                    }
                }
            }

            AddRow(_points[_pointCount - 1], _pointAges[_pointCount - 1]);
        }

        // Movement per unit of age. Between two pieces it is the average across both. At an end there is
        // only one piece, so it continues the bend that the next point shows.
        private Vector2 VelocityAt(int point)
        {
            int last = _pointCount - 1;
            if (last < 2)
            {
                return AverageVelocity(0, last);
            }

            if (point == 0)
            {
                return (2f * AverageVelocity(0, 1)) - AverageVelocity(0, 2);
            }

            if (point == last)
            {
                return (2f * AverageVelocity(last - 1, last)) - AverageVelocity(last - 2, last);
            }

            return AverageVelocity(point - 1, point + 1);
        }

        private Vector2 AverageVelocity(int newer, int older)
        {
            float elapsed = _pointAges[older] - _pointAges[newer];
            return elapsed > 0f ? (_points[older] - _points[newer]) / elapsed : Vector2.zero;
        }

        private static Vector2 Hermite(Vector2 from, Vector2 leaving, Vector2 to, Vector2 arriving, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return (((2f * t3) - (3f * t2) + 1f) * from)
                + ((t3 - (2f * t2) + t) * leaving)
                + (((3f * t2) - (2f * t3)) * to)
                + ((t3 - t2) * arriving);
        }

        private void AddRow(Vector2 position, float age)
        {
            _positions[_rowCount] = position;
            _ages[_rowCount] = age;
            _rowCount++;
        }

        private void AddStrip(float maxWidth, float minWidth, Gradient gradient)
        {
            float length = 0f;
            for (int row = 1; row < _rowCount; row++)
            {
                length += Vector2.Distance(_positions[row - 1], _positions[row]);
            }

            if (length < maxWidth * MinRowSpacing)
            {
                // A resting finger that trembles a little. There is no direction to draw.
                return;
            }

            int firstVertex = VertexCount;
            Vector2 direction = (_positions[0] - _positions[1]).normalized;
            Color32 headColor = ColorAt(gradient, 0f, _ages[0]);
            AddVertices(_positions[0] + (direction * (maxWidth * 0.5f)), direction, maxWidth, headColor, 0f, 1f);

            float travelled = 0f;
            for (int row = 0; row < _rowCount; row++)
            {
                if (row > 0)
                {
                    travelled += Vector2.Distance(_positions[row - 1], _positions[row]);
                }

                float along = travelled / length;
                direction = DirectionAt(row, direction);
                Color32 color = ColorAt(gradient, along, _ages[row]);
                AddVertices(_positions[row], direction, Mathf.Lerp(maxWidth, minWidth, along), color, along, 0f);
            }

            for (int vertex = firstVertex; vertex < VertexCount - 2; vertex += 2)
            {
                AddQuad(vertex);
            }
        }

        // The average of the directions into and out of a point, which keeps the edges smooth in turns.
        private Vector2 DirectionAt(int row, Vector2 previous)
        {
            Vector2 sum = Vector2.zero;
            if (row > 0)
            {
                sum += (_positions[row - 1] - _positions[row]).normalized;
            }

            if (row < _rowCount - 1)
            {
                sum += (_positions[row] - _positions[row + 1]).normalized;
            }

            return sum.sqrMagnitude > MinDirectionSqrLength ? sum.normalized : previous;
        }

        // Fades with age and towards the tail, so even a trail that has just begun has a soft end.
        private static Color32 ColorAt(Gradient gradient, float along, float age)
        {
            Color color = gradient.Evaluate(along).linear;
            float faded = Mathf.Max(along, age);
            color.a *= 1f - (faded * faded);
            return color;
        }

        private void AddVertices(Vector2 centre, Vector2 direction, float width, Color32 color, float along, float tip)
        {
            Vector2 side = new Vector2(-direction.y, direction.x) * (width * 0.5f);
            Vertices[VertexCount++] = new BladeRibbonVertex
            {
                Position = centre + side,
                Color = color,
                Uv = new Vector3(along, 0f, tip)
            };
            Vertices[VertexCount++] = new BladeRibbonVertex
            {
                Position = centre - side,
                Color = color,
                Uv = new Vector3(along, 1f, tip)
            };
        }

        private void AddQuad(int vertex)
        {
            Indices[IndexCount++] = (ushort)vertex;
            Indices[IndexCount++] = (ushort)(vertex + 1);
            Indices[IndexCount++] = (ushort)(vertex + 2);
            Indices[IndexCount++] = (ushort)(vertex + 2);
            Indices[IndexCount++] = (ushort)(vertex + 1);
            Indices[IndexCount++] = (ushort)(vertex + 3);
        }
    }
}
