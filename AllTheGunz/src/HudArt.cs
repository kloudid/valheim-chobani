using UnityEngine;

namespace AllTheGunz
{
    // Generate once and reuse across weapon swaps. The inventory keeps its original sprite.
    internal static class HudArt
    {
        private static Sprite plate, rounds, rifleRounds;

        internal static void Prepare()
        {
            if (!plate) plate = MakePlate();
            if (!rounds && Items.RoundIcon) rounds = MakeRounds(Items.RoundIcon.texture);
            if (!rifleRounds && Items.RifleRoundIcon) rifleRounds = MakeRounds(Items.RifleRoundIcon.texture);
        }

        internal static Sprite Plate { get { return plate; } }
        internal static Sprite Rounds { get { return rounds ? rounds : Items.RoundIcon; } }
        internal static Sprite RifleRounds { get { return rifleRounds ? rifleRounds : Items.RifleRoundIcon; } }

        private static Sprite Finish(Texture2D texture, string name, FilterMode filter)
        {
            texture.name = name;
            texture.filterMode = filter;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        private static Sprite MakePlate()
        {
            const int w = 132, h = 30;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var random = new System.Random(912);
            for (int y = 0; y < h; ++y)
            {
                int streak = 0;
                for (int x = 0; x < w; ++x)
                {
                    // Cut corners, a worn brass bevel and broken horizontal grain.
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int edge = Mathf.Min(Mathf.Min(dx, dy), dx + dy - 4);
                    if (x % 6 == 0 || random.Next(8) == 0) streak = random.Next(-5, 6);
                    int grain = streak + random.Next(-4, 5);
                    Color32 pixel;
                    if (edge < 0) pixel = new Color32(0, 0, 0, 0);
                    else if (edge == 0) pixel = new Color32(17, 13, 10, 241);
                    else if (edge == 1)
                    {
                        int brass = (y > h / 2 ? 145 : 91) + 3 * grain;
                        pixel = new Color32((byte)brass, (byte)(brass * .77f), (byte)(brass * .44f), 234);
                    }
                    else
                    {
                        int v = 24 + grain + y / 5;
                        pixel = new Color32((byte)(v - 3), (byte)v, (byte)(v + 2), 232);
                    }
                    texture.SetPixel(x, y, pixel);
                }
            }
            return Finish(texture, "ATG Weathered Metal", FilterMode.Point);
        }

        private static Sprite MakeRounds(Texture2D source)
        {
            // Average the original render at HUD scale, weighting by coverage to
            // avoid dark halos around the tips. Lift midtones and preserve alpha.
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; ++y)
            for (int x = 0; x < size; ++x)
            {
                Color sum = Color.clear;
                float coverage = 0;
                for (int j = 0; j < 4; ++j)
                for (int i = 0; i < 4; ++i)
                {
                    var c = source.GetPixelBilinear((x + (i + .5f) / 4f) / size, (y + (j + .5f) / 4f) / size);
                    coverage += c.a;
                    sum += c * c.a;
                }
                var color = sum / Mathf.Max(.001f, coverage);
                texture.SetPixel(x, y, new Color(Lift(color.r), Lift(color.g), Lift(color.b), coverage / 16f));
            }
            return Finish(texture, "ATG HUD Rounds", FilterMode.Bilinear);
        }

        private static float Lift(float v)
        {
            return Mathf.Clamp01(v + .74f * v * (1f - v));
        }

        internal static void Dispose()
        {
            foreach (var sprite in new[] { plate, rounds, rifleRounds })
            {
                if (!sprite) continue;
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
            plate = rounds = rifleRounds = null;
        }
    }
}
