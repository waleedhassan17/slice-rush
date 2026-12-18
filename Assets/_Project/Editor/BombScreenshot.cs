using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using SliceRush.Gameplay;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Takes the pictures that show the bomb reads without colour: the Game scene's own camera and light, the bomb
    /// prefab set up as it is in play, written to Logs/bomb-colour.png and Logs/bomb-greyscale.png (and the whole
    /// frame beside them). It needs a real graphics device, so run it without <c>-nographics</c>:
    /// <c>Unity -batchmode -projectPath . -executeMethod SliceRush.EditorTools.BombScreenshot.RunCapture -quit</c>.
    /// It changes no asset and leaves the scene unsaved.
    /// </summary>
    public static class BombScreenshot
    {
        private const int FrameWidth = 1920;
        private const int FrameHeight = 1080;

        // The size of the close-up around the bomb, in pixels.
        private const int CropSize = 420;

        // Where the bomb is put, in world units, and how far in front of it the core sits (in radii, as in play).
        private static readonly Vector3 BombPosition = new Vector3(0f, 1f, 0f);
        private const float CoreDistance = 1.12f;
        private const float BombRadius = 0.5f;

        /// <summary>Menu entry for the same capture, from the Editor.</summary>
        [MenuItem("Slice Rush/Tools/Capture Bomb Screenshot")]
        public static void Capture()
        {
            RunCapture();
        }

        /// <summary>Batch entry point.</summary>
        public static void RunCapture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Debug.LogError("[Screenshot] There is no graphics device. Run without -nographics.");
                EditorApplication.Exit(1);
                return;
            }

            EditorSceneManager.OpenScene(AssetPaths.GameScene, OpenSceneMode.Single);
            Camera camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.BombPrefab);
            if (camera == null || prefab == null)
            {
                Debug.LogError("[Screenshot] The Game scene has no main camera, or there is no bomb prefab. Run Slice Rush/Setup/Day 6.");
                EditorApplication.Exit(1);
                return;
            }

            var bomb = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            bomb.transform.position = BombPosition;
            var component = bomb.GetComponent<Bomb>();

            // The pod turned a little, as it is when it spins. Turned first: the core is its child.
            bomb.transform.rotation = Quaternion.Euler(18f, 25f, 12f);

            // The core as it is at the top of its pulse, in front of the pod and never turned with it.
            Transform core = component.Core.transform;
            core.SetPositionAndRotation(BombPosition + (Vector3.back * (BombRadius * CoreDistance)), Quaternion.identity);
            component.Core.color = new Color(1f, 0.86f, 0.36f, 1f);

            Texture2D frame = Render(camera);
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/bomb-colour-full.png", frame.EncodeToPNG());
            Texture2D grey = Greyscale(frame);
            File.WriteAllBytes("Logs/bomb-greyscale-full.png", grey.EncodeToPNG());

            // Viewport coordinates, because the camera's own pixel size is not the size of this picture.
            Vector3 centre = camera.WorldToViewportPoint(BombPosition);
            int x = Mathf.Clamp(Mathf.RoundToInt(centre.x * FrameWidth) - (CropSize / 2), 0, FrameWidth - CropSize);
            int y = Mathf.Clamp(Mathf.RoundToInt(centre.y * FrameHeight) - (CropSize / 2), 0, FrameHeight - CropSize);
            Texture2D colourCrop = Crop(frame, x, y);
            Texture2D greyCrop = Crop(grey, x, y);
            File.WriteAllBytes("Logs/bomb-colour.png", colourCrop.EncodeToPNG());
            File.WriteAllBytes("Logs/bomb-greyscale.png", greyCrop.EncodeToPNG());

            float contrast = MeasureContrast(greyCrop);
            Debug.Log($"[Screenshot] Wrote Logs/bomb-colour.png and Logs/bomb-greyscale.png ({CropSize}x{CropSize}). " +
                      $"Grey range in the close-up: {contrast:F2} (0 is flat, 1 is black to white).");

            Object.DestroyImmediate(frame);
            Object.DestroyImmediate(grey);
            Object.DestroyImmediate(colourCrop);
            Object.DestroyImmediate(greyCrop);
            Object.DestroyImmediate(bomb);
            EditorApplication.Exit(0);
        }

        private static Texture2D Render(Camera camera)
        {
            var target = new RenderTexture(FrameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            camera.targetTexture = target;
            camera.aspect = FrameWidth / (float)FrameHeight;
            camera.Render();
            camera.targetTexture = previousTarget;

            RenderTexture.active = target;
            var texture = new Texture2D(FrameWidth, FrameHeight, TextureFormat.RGBA32, false, false);
            texture.ReadPixels(new Rect(0, 0, FrameWidth, FrameHeight), 0, 0);
            texture.Apply();
            RenderTexture.active = previousActive;
            target.Release();
            Object.DestroyImmediate(target);
            return texture;
        }

        // The usual weights of red, green and blue, on the colours as they were drawn.
        private static Texture2D Greyscale(Texture2D source)
        {
            Color32[] pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                byte grey = (byte)Mathf.RoundToInt((0.299f * pixels[i].r) + (0.587f * pixels[i].g) + (0.114f * pixels[i].b));
                pixels[i] = new Color32(grey, grey, grey, 255);
            }

            var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false);
            result.SetPixels32(pixels);
            result.Apply();
            return result;
        }

        private static Texture2D Crop(Texture2D source, int x, int y)
        {
            var result = new Texture2D(CropSize, CropSize, TextureFormat.RGBA32, false, false);
            result.SetPixels(source.GetPixels(x, y, CropSize, CropSize));
            result.Apply();
            return result;
        }

        // The spread between the dark and bright ends of the close-up, ignoring the extreme 2% at each end.
        private static float MeasureContrast(Texture2D grey)
        {
            Color32[] pixels = grey.GetPixels32();
            var counts = new int[256];
            for (int i = 0; i < pixels.Length; i++)
            {
                counts[pixels[i].r]++;
            }

            int skip = pixels.Length / 50;
            int low = 0;
            for (int seen = 0; low < 255 && seen + counts[low] <= skip; low++)
            {
                seen += counts[low];
            }

            int high = 255;
            for (int seen = 0; high > 0 && seen + counts[high] <= skip; high--)
            {
                seen += counts[high];
            }

            return (high - low) / 255f;
        }
    }
}
