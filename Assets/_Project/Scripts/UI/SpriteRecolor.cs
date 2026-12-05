using System.Collections.Generic;
using Codebound.Core;
using UnityEngine;

namespace Codebound.UI
{
    // Palette swap for the 16x16 warden sprites: replaces only the two skin colors and keeps
    // hair, clothes and outline exactly as drawn. Results are cached per (sprite, skin).
    public static class SpriteRecolor
    {
        static readonly Dictionary<(Sprite, int), Sprite> Cache = new Dictionary<(Sprite, int), Sprite>();

        public static Sprite WithSkin(Sprite source, int skinId)
        {
            if (source == null) return null;
            var skin = SkinCatalog.Get(skinId);
            if (skin.Id == SkinCatalog.DefaultId) return source;
            if (Cache.TryGetValue((source, skin.Id), out var cached) && cached != null) return cached;

            var original = SkinCatalog.Get(SkinCatalog.DefaultId);
            var texture = source.texture;
            var pixels = Swap(ReadPixels(texture), original, skin);

            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, // keep pixel art crisp
                wrapMode = TextureWrapMode.Clamp
            };
            copy.SetPixels32(pixels);
            copy.Apply();

            var sprite = Sprite.Create(copy, source.rect, source.pivot / source.rect.size, source.pixelsPerUnit);
            Cache[(source, skin.Id)] = sprite;
            return sprite;
        }

        // The project imports art as non-readable (see ArtImportRules), so copy it through the GPU to read pixels.
        static Color32[] ReadPixels(Texture2D texture)
        {
            var target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(texture, target);
            RenderTexture.active = target;

            var readable = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            readable.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var pixels = readable.GetPixels32();
            Object.Destroy(readable);
            return pixels;
        }

        // Pure pixel logic, easy to unit test: every pixel equal to from.Light or from.Shadow becomes the matching color of to.
        public static Color32[] Swap(Color32[] pixels, SkinInfo from, SkinInfo to)
        {
            var result = new Color32[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var rgb = (p.r << 16) | (p.g << 8) | p.b;
                if (p.a > 0 && rgb == from.Light) result[i] = ToColor(to.Light, p.a);
                else if (p.a > 0 && rgb == from.Shadow) result[i] = ToColor(to.Shadow, p.a);
                else result[i] = p;
            }
            return result;
        }

        static Color32 ToColor(int rgb, byte alpha) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
    }
}
