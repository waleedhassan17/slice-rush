using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Writes pictures that the setup scripts make by code, as PNG files with their import settings. A picture
    /// that is already there is left alone, so a second run changes nothing and a hand-edited one is kept.
    /// </summary>
    public static class ProceduralTextures
    {
        /// <summary>How a generated picture is imported.</summary>
        public enum Kind
        {
            /// <summary>An ordinary colour picture for a material.</summary>
            Color,

            /// <summary>A colour picture that repeats across, so it can wrap round a fruit without a seam.</summary>
            ColorRepeating,

            /// <summary>A sprite with a soft edge, drawn without a mesh outline.</summary>
            Sprite
        }

        /// <summary>
        /// Makes a PNG from pixels and imports it. Does nothing if the file exists. Returns the imported texture.
        /// </summary>
        /// <param name="assetPath">Where the file goes, such as Assets/_Project/Art/Textures/Dot.png.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="generate">Makes the pixels, row by row from the bottom left. Only called when the file is missing.</param>
        /// <param name="kind">How to import it.</param>
        /// <param name="pixelsPerUnit">For sprites: how many pixels make one world unit.</param>
        public static Texture2D EnsurePng(
            string assetPath, int width, int height, Func<Color32[]> generate, Kind kind, float pixelsPerUnit = 100f)
        {
            if (!File.Exists(assetPath))
            {
                Color32[] pixels = generate();
                if (pixels.Length != width * height)
                {
                    throw new ArgumentException($"{assetPath}: expected {width * height} pixels but got {pixels.Length}.");
                }

                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
                texture.SetPixels32(pixels);
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
                File.WriteAllBytes(assetPath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                Configure(assetPath, kind, pixelsPerUnit);
                Debug.Log($"[Setup] Created {assetPath}");
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath)
                ?? throw new FileNotFoundException("A generated picture could not be loaded.", assetPath);
        }

        /// <summary>Loads the sprite of a texture that was imported as a sprite.</summary>
        public static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath)
                ?? throw new FileNotFoundException("A generated sprite could not be loaded.", assetPath);
        }

        /// <summary>A soft round dot, white with a falling alpha. Used for juice particles.</summary>
        public static Color32[] SoftDot(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt(((x - centre) * (x - centre)) + ((y - centre) * (y - centre))) / centre;
                    float falloff = Mathf.Clamp01(1f - distance);
                    byte alpha = (byte)Mathf.RoundToInt(255f * falloff * falloff * (3f - (2f * falloff)));
                    pixels[(y * size) + x] = new Color32(255, 255, 255, alpha);
                }
            }

            return pixels;
        }

        private static void Configure(string assetPath, Kind kind, float pixelsPerUnit)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.isReadable = false;
            importer.mipmapEnabled = kind != Kind.Sprite;
            importer.wrapMode = kind == Kind.ColorRepeating ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            if (kind == Kind.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                importer.SetTextureSettings(settings);
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
            }

            importer.SaveAndReimport();
        }
    }
}
