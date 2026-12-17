using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes what the stains of juice need: four white pictures, a material that draws them behind the fruit, and the
    /// Splatter prefab. Safe to run again.
    /// </summary>
    internal static class SplatterBuilder
    {
        // A stain picture is this wide in world units at scale 1. A fruit of the usual size is about one unit across.
        private const float PictureWorldSize = 1.6f;

        /// <summary>Makes the pictures, the material and the prefab, unless they exist.</summary>
        public static void CreateAssets()
        {
            float pixelsPerUnit = FruitTextureGenerator.SplatterSize / PictureWorldSize;
            for (int i = 0; i < FruitTextureGenerator.SplatterVariants; i++)
            {
                int variant = i;
                ProceduralTextures.EnsurePng(
                    PicturePath(i),
                    FruitTextureGenerator.SplatterSize,
                    FruitTextureGenerator.SplatterSize,
                    () => FruitTextureGenerator.Splatter(variant),
                    ProceduralTextures.Kind.Sprite,
                    pixelsPerUnit);
            }

            // Unlike the juice, a stain is behind the fruit, so it is hidden where a fruit is in front of it.
            AssetFactory.CreateMaterialIfMissing(
                AssetPaths.SplatterMaterial,
                AssetPaths.JuiceShader,
                material => material.SetFloat("_ZTest", (float)CompareFunction.LessEqual));
            UnityEditor.AssetDatabase.SaveAssets();

            PrefabAssets.Build(AssetPaths.SplatterPrefab, (root, _) =>
            {
                Splatter splatter = root.GetOrAdd<Splatter>();
                SpriteRenderer renderer = root.GetOrAdd<SpriteRenderer>();
                renderer.sharedMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.SplatterMaterial);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                AssetFactory.SetReference(splatter, "_renderer", renderer);
            });
        }

        /// <summary>The four stain sprites, in order. They must have been made.</summary>
        public static Sprite[] LoadSprites()
        {
            var sprites = new Sprite[FruitTextureGenerator.SplatterVariants];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = ProceduralTextures.LoadSprite(PicturePath(i));
            }

            return sprites;
        }

        private static string PicturePath(int index)
        {
            return string.Format(AssetPaths.SplatterPictureFormat, index + 1);
        }
    }
}
