using System;
using UnityEngine;

namespace ThiefMod
{
	/// <summary>
	/// Two wear slots for the Thief gear. The game already has two spare character slots (0 and 1, shown as the two dark striped boxes
	/// at the top of the equipment column) that nothing uses: Thief puts the Soft-soled Shoes in slot 0 and the Thief's Gloves in slot 1.
	/// </summary>
	internal static class WearSlots
	{
		internal const string ShoesCat = "Thief Shoes", GlovesCat = "Thief Gloves";
		private static bool drawn;
		// the slot object the pictures and covers were set up on; a new one means the game rebuilt the inventory screen
		private static Slot setupOn;
		private static Sprite shoesIcon, glovesIcon;

		private static readonly string[] GloveArt =
		{
			"....##.##.......",
			"....##.##.##....",
			"..#.##.##.##.#..",
			"..#.##.##.##.#..",
			"..#.##.##.##.#..",
			"..############..",
			"###.########.##.",
			"##############..",
			".############...",
			"..###########...",
			"...##########...",
			"....########....",
			"....########....",
			"....########....",
		};

		private static readonly string[] ShoeArt =
		{
			"......####......",
			"......####......",
			"......#####.....",
			"......######....",
			"......#######...",
			"......########..",
			".....##########.",
			"...############.",
			"################",
			"################",
			"################",
			"################",
			"................",
			"################",
		};

		/// <summary>Called every few seconds: sets up the two slots once the inventory exists (and again if the game resets them).</summary>
		internal static void Ensure()
		{
			if (ThiefPlugin.WearSlotsOn == null || !ThiefPlugin.WearSlotsOn.Value) return;
			Inventory inv = Inventory.instance;
			if (inv == null || inv.CharacterSlots == null || inv.CharacterSlots.Length < 2 || inv.CharacterSlots[0] == null || inv.CharacterSlots[1] == null) return;
			SetCats(inv.CharacterSlots[0], ShoesCat);
			SetCats(inv.CharacterSlots[1], GlovesCat);
			// Reloading a scene (for example leaving prison) creates a new inventory screen, with the striped covers
			// back on top of the two slots. Forget what was done to the old one so it is done again.
			Slot first = inv.CharacterSlots[0].slot;
			if (setupOn != first) { setupOn = first; drawn = false; covers = null; }
			if (!drawn) { drawn = true; DrawIcons(inv); }
			Show(inv);
			HideCovers(inv);
		}

		/// <summary>The game can leave these two spare slot objects switched off, so they never show up in the equipment column. Switch them on.</summary>
		private static Transform[] covers;

		/// <summary>The game draws a striped "Disabled Slots" box and two "Not available" markers over these two spare slots. Hide them.</summary>
		private static void HideCovers(Inventory inv)
		{
			try
			{
				if (covers == null)
				{
					Slot s0 = inv.CharacterSlots[0].slot;
					if (s0 == null || s0.transform.parent == null || s0.transform.parent.parent == null) return;
					System.Collections.Generic.List<Transform> list = new System.Collections.Generic.List<Transform>();
					foreach (Transform t in s0.transform.parent.parent.GetComponentsInChildren<Transform>(true))
						if (t.name == "Disabled Slots" || t.name == "Not available slots") list.Add(t);
					covers = list.ToArray();
					ThiefPlugin.Log.LogInfo("Thief: hiding " + covers.Length + " cover object(s) over the wear slots.");
				}
				foreach (Transform t in covers) if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
			}
			catch (Exception e) { ThiefPlugin.Log.LogWarning("Thief: hide covers: " + e.Message); }
		}

		private static void Show(Inventory inv)
		{
			try
			{
				for (int i = 0; i < 2; i++)
				{
					Slot sl = inv.CharacterSlots[i].slot;
					if (sl != null && !sl.gameObject.activeSelf) sl.gameObject.SetActive(true);
				}
			}
			catch (Exception) { }
		}

		private static void SetCats(SlotController s, string cat)
		{
			if (s.AllowedCategories == null || s.AllowedCategories.Length != 1 || s.AllowedCategories[0] != cat) s.AllowedCategories = new[] { cat };
		}

		internal static bool Worn(int slot, int id)
		{
			try
			{
				SlotController s = Inventory.instance.CharacterSlots[slot];
				return s != null && s.itemStack != null && s.itemStack.itemId == id && s.itemStack.itemAmount > 0;
			}
			catch (Exception) { return false; }
		}

		private static void DrawIcons(Inventory inv)
		{
			try
			{
				Sprite basis = inv.inventoryPanelUI != null ? inv.inventoryPanelUI.headSlot : null;
				if (basis == null || basis.texture == null) { drawn = false; return; }
				shoesIcon = Build(basis, ShoeArt);
				glovesIcon = Build(basis, GloveArt);
				if (shoesIcon != null && inv.CharacterSlots[0].slot != null && inv.CharacterSlots[0].slot.slotImage != null) inv.CharacterSlots[0].slot.slotImage.sprite = shoesIcon;
				if (glovesIcon != null && inv.CharacterSlots[1].slot != null && inv.CharacterSlots[1].slot.slotImage != null) inv.CharacterSlots[1].slot.slotImage.sprite = glovesIcon;
			}
			catch (Exception e) { ThiefPlugin.Log.LogWarning("Thief: slot icons: " + e.Message); }
		}

		/// <summary>A slot picture in the style of the head slot: its own background and border with our shape in place of the silhouette.</summary>
		private static Sprite Build(Sprite basis, string[] art)
		{
			Texture2D src = basis.texture;
			Rect r = basis.textureRect;
			int w = (int)r.width, h = (int)r.height;
			RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(src, rt);
			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;
			Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
			copy.ReadPixels(new Rect(r.x, src.height - r.y - r.height, w, h), 0, 0);
			copy.Apply();
			RenderTexture.active = prev;
			RenderTexture.ReleaseTemporary(rt);

			Color[] px = copy.GetPixels();
			// background colour: the pixel just inside the border, near a corner
			int bx = Mathf.Max(3, w / 10), by = Mathf.Max(3, h / 10);
			Color bg = px[by * w + bx];
			int border = Mathf.Max(2, Mathf.Min(w, h) / 12);
			for (int y = border; y < h - border; y++)
				for (int x = border; x < w - border; x++)
					if (px[y * w + x].a > 0.01f) px[y * w + x] = bg;
			Color ink = new Color(bg.r * 0.5f, bg.g * 0.5f, bg.b * 0.5f, bg.a);
			int cols = art[0].Length, rows = art.Length;
			float scale = Mathf.Min((w - 2f * border) * 0.7f / cols, (h - 2f * border) * 0.7f / rows);
			int cell = Mathf.Max(1, Mathf.FloorToInt(scale));
			int ox = (w - cols * cell) / 2, oy = (h - rows * cell) / 2;
			for (int ry = 0; ry < rows; ry++)
				for (int cx = 0; cx < cols; cx++)
				{
					if (art[ry][cx] != '#') continue;
					for (int dy = 0; dy < cell; dy++)
						for (int dx = 0; dx < cell; dx++)
						{
							int x = ox + cx * cell + dx, y = oy + (rows - 1 - ry) * cell + dy;
							if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = ink;
						}
				}
			copy.SetPixels(px);
			copy.filterMode = FilterMode.Point;
			copy.Apply();
			return Sprite.Create(copy, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), basis.pixelsPerUnit);
		}
	}
}
