using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    // Use Valheim's own animated clothing layers. Each slot is independently
    // applied and cleared by VisEquipment, including on remote characters.
    internal static class NightguardUndersuit
    {
        private const int Size = 256;

        internal static void Apply(Data.SharedData data)
        {
            bool upper = data.m_itemType == Data.ItemType.Chest;
            string prefix = upper ? "_Chest" : "_Legs";
            // Never change the shared iron material used by the original prefab.
            var cloth = new Material(data.m_armorMaterial);
            cloth.name = upper ? "Nightguard combat shirt" : "Nightguard trousers";
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                // The mirrored body atlas has separate strips for the trunk,
                // arms (including fingers), and the underside of the feet.
                bool trunk = x >= 32 && x < 74;
                bool arm = x >= 90 && x < 134 && y >= 126 && y <= 192 &&
                    (x < 117 || y < 188);
                bool sole = x >= 88 && x < 118 && y >= 242;
                if (upper ? !((trunk && y >= 202 && y < 246) || arm)
                          : !((trunk && y >= 126 && y < 207) || sole)) continue;

                bool glove = arm && y < 153;
                bool boot = !upper && (sole || y < 163);
                bool cuff = arm && (y == 152 || y == 153);
                bool seam = trunk && (x == 39 || x == 62 || y == 203);
                // Small deterministic weave with charcoal reinforcement panels.
                int grain = (x * 37 + y * 13 + x * y * 5) % 9;
                int shade = (glove || boot ? 17 : 26) + grain + ((x + y) % 4 == 0 ? 3 : 0);
                if (cuff || seam) shade += 14;
                pixels[y * Size + x] = new Color32((byte)shade, (byte)(shade + 3), (byte)(shade + 7), 255);
            }

            var fabric = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            fabric.name = cloth.name + " weave";
            fabric.filterMode = FilterMode.Point;
            fabric.wrapMode = TextureWrapMode.Clamp;
            fabric.SetPixels32(pixels);
            fabric.Apply(false, true);
            cloth.SetTexture(prefix + "Tex", fabric);
            cloth.SetTexture(prefix + "BumpMap", Texture2D.normalTexture);
            cloth.SetTexture(prefix + "Metal", Texture2D.blackTexture);
            data.m_armorMaterial = cloth;
            if (cloth.GetTexture(prefix + "Tex") == fabric)
                Debug.Log("[AllTheGunz] Applied " + fabric.name);
        }
    }
}
