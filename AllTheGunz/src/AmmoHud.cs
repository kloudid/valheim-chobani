using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    // One compact panel follows the equipped pistol. All dimensions are canvas
    // units, so the panel inherits the same UI scale as Valheim's hotbar.
    internal static class AmmoHud
    {
        private static readonly Color Gold = new Color(1f, .76f, .23f);
        private static readonly Color Empty = new Color(1f, .4f, .3f);
        private static RectTransform panel, progress;
        private static TMP_Text magazine, reserve;
        private static TMP_Text hint;
        private static RectTransform hintPlate;
        private static Image icon;
        private static Image pulse;
        private static float flashStart = -1f;
        private const float FlashDuration = .34f;
        private static Data tracked;
        private static int slotIndex, lastReady = -1, lastReserve = -1;
        private static float retryAt;

        internal static void Update()
        {
            var player = Player.m_localPlayer;
            var item = player && !player.IsDead() ? player.GetCurrentWeapon() : null;
            if (!Magazine.IsFirearm(item) || item.m_gridPos.y != 0 || !Hud.instance)
            {
                if (tracked != null) Clear();
                return;
            }

            if (tracked != item || !panel || !icon || item.m_gridPos.x != slotIndex ||
                icon.sprite != item.GetIcon())
            {
                if (tracked != null) Clear();
                // Avoid repeated scene searches while the hotbar is being rebuilt.
                if (Time.unscaledTime < retryAt) return;
                retryAt = Time.unscaledTime + .25f;
                if (!Attach(item)) return;
                retryAt = 0f;
            }

            bool visible = Hud.instance.IsVisible() && !Hud.IsUserHidden() && !Game.IsPaused()
                && !InventoryGui.IsVisible() && !Console.IsVisible() && !Menu.IsVisible();
            if (panel.gameObject.activeSelf != visible)
            {
                panel.gameObject.SetActive(visible);
                if (!visible) lastReady = -1;
            }
            if (!visible) return;

            // Inventory includes the ready rounds until the game consumes them.
            // Sum all matching stacks and show only the excess as reserve.
            int total = 0;
            foreach (var entry in player.GetInventory().GetAllItems())
                if (entry.m_shared.m_itemType == Data.ItemType.Ammo && entry.m_shared.m_ammoType == item.m_shared.m_ammoType)
                    total += entry.m_stack;
            int ready = Magazine.Ready(item, total);
            int spare = total - ready;
            if (ready != lastReady)
            {
                // One pulse on the downward transition only, never on equip or reload.
                if (lastReady > 3 && ready == 3 && !Magazine.IsReloading(item))
                    flashStart = Time.time;
                magazine.text = ready + "<size=78%><color=#DED7C6>/" + Magazine.Capacity(item) + "</color></size>";
                magazine.color = ready == 0 ? Empty : ready <= 3 ? Gold : Color.white;
                lastReady = ready;
            }
            if (spare != lastReserve)
            {
                reserve.text = spare.ToString();
                reserve.color = spare == 0 ? Gold : new Color(.94f, .91f, .83f);
                lastReserve = spare;
            }
            bool loading = Magazine.IsReloading(item);
            bool emptyPair = ready == 0 && !loading && !Magazine.IsRifle(item) && Items.HasNightguard(player);
            if (hintPlate.gameObject.activeSelf != emptyPair) hintPlate.gameObject.SetActive(emptyPair);
            if (emptyPair)
            {
                hint.text = spare > 0 ? reloadText : "No 9mm ammo";
                hint.color = spare > 0 ? Gold : Empty;
            }
            if (flashStart >= 0f)
            {
                float t = (Time.time - flashStart) / FlashDuration;
                if (t >= 1f || ready != 3 || loading)
                {
                    flashStart = -1f;
                    pulse.enabled = false;
                    if (ready == 3) magazine.color = Gold;
                }
                else
                {
                    // Quick warm highlight, then ease back to the steady low-ammo color.
                    float strength = Mathf.SmoothStep(0f, 1f, t / .18f)
                        * (1f - Mathf.SmoothStep(0f, 1f, (t - .18f) / .82f));
                    pulse.enabled = true;
                    pulse.color = new Color(1f, .58f, .09f, .22f * strength);
                    magazine.color = Color.Lerp(Gold, Color.white, strength);
                }
            }
            if (progress.gameObject.activeSelf != loading) progress.gameObject.SetActive(loading);
            if (loading) progress.anchorMax = new Vector2(Magazine.ReloadProgress, 0f);
        }

        private static string reloadText;

        internal static bool ShowsHint(Data item)
        {
            return tracked == item && hintPlate && hintPlate.gameObject.activeInHierarchy;
        }

        private static bool Attach(Data item)
        {
            var bar = Hud.instance.GetComponentInChildren<HotkeyBar>();
            if (!bar) bar = Object.FindFirstObjectByType<HotkeyBar>();
            if (!bar) return false;
            slotIndex = item.m_gridPos.x;
            foreach (Transform slot in bar.transform)
            {
                if (Mathf.Abs(slot.localPosition.x - slotIndex * bar.m_elementSpace) > .5f) continue;
                var node = slot.Find("icon");
                var image = node ? node.GetComponent<Image>() : null;
                if (!image || image.sprite != item.GetIcon()) continue;
                var sample = slot.GetComponentInChildren<TMP_Text>(true);
                if (!sample || !sample.font) continue;
                icon = image;
                tracked = item;
                panel = Box(slot, "ATG Ammo", HudArt.Plate ? Color.white : new Color(.055f, .045f, .03f, .86f), 0, 132, 30);
                panel.GetComponent<Image>().sprite = HudArt.Plate;
                panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0f);
                panel.pivot = new Vector2(.5f, 1f);
                panel.anchoredPosition = new Vector2(slotIndex == 0 ? 12f : 0f, -4f);
                pulse = Box(panel, "Low ammo", Color.clear, -34f, 58f, 24f).GetComponent<Image>();
                pulse.enabled = false;
                magazine = Number("Ready", sample, -34f, 60f, 22f);
                Box(panel, "Divider", new Color(1f, .88f, .63f, .36f), -2f, 1f, 18f);
                var rounds = Box(panel, "Ammunition", Color.white, 12f, 24f, 24f);
                rounds.GetComponent<Image>().sprite = item.m_shared.m_ammoType == Items.RifleCaliber
                    ? HudArt.RifleRounds : HudArt.Rounds;
                reserve = Number("Reserve", sample, 44f, 38f, 17f);
                hintPlate = Box(panel, "Reload hint", new Color(.055f, .045f, .03f, .94f), 0, 132, 23);
                hintPlate.anchoredPosition = new Vector2(0f, -27f);
                hint = Number("Action", sample, 0, 124f, 16f);
                hint.rectTransform.SetParent(hintPlate, false);
                reloadText = "Reload [" + Plugin.Reload.Value + "]";
                hintPlate.gameObject.SetActive(false);
                progress = Box(panel, "Reload", Gold, 0, 0, 3f);
                progress.anchorMin = progress.anchorMax = Vector2.zero;
                progress.pivot = new Vector2(.5f, 1f);
                progress.anchoredPosition = Vector2.zero;
                return true;
            }
            return false;
        }

        private static RectTransform Box(Transform parent, string name, Color color, float x, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, 0f);
            return rect;
        }

        private static TMP_Text Number(string name, TMP_Text sample, float x, float w, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = panel.gameObject.layer;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(panel, false);
            text.rectTransform.sizeDelta = new Vector2(w, 28f);
            text.rectTransform.anchoredPosition = new Vector2(x, 0f);
            text.raycastTarget = false;
            text.font = sample.font;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 11f;
            text.fontSizeMax = size;
            text.fontSize = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        internal static void Clear()
        {
            if (panel) Object.Destroy(panel.gameObject);
            panel = progress = hintPlate = null;
            magazine = reserve = hint = null;
            tracked = null;
            icon = pulse = null;
            flashStart = -1f;
            lastReady = lastReserve = -1;
        }
    }
}
