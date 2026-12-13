using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.Gameplay
{
    /// <summary>One corner of the blade trail. The fields match <see cref="Layout"/> byte for byte.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BladeRibbonVertex
    {
        /// <summary>World position.</summary>
        public Vector3 Position;

        /// <summary>Trail colour in linear space. Alpha is the fade.</summary>
        public Color32 Color;

        /// <summary>
        /// x runs along the trail from the finger (0) to the tail (1), y runs across it (0 to 1), and
        /// z runs through the rounded tip in front of the finger (0 to 1).
        /// </summary>
        public Vector3 Uv;

        /// <summary>Describes this struct to the graphics API.</summary>
        public static VertexAttributeDescriptor[] Layout => new[]
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3)
        };
    }
}
