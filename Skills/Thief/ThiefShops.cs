using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace ThiefMod
{
	/// <summary>
	/// Sells the Thief items in item shops of the tenement zone and the bazaar. Once per in-game day, when a shop is loaded and you are
	/// not trading, the items it does not have are put in its stock (a few of each). Nothing is added while the shop's window is open.
	/// </summary>
	internal static class ThiefShops
	{
		private static float next;
		private static readonly Dictionary<string, string> days = new Dictionary<string, string>();
		private static readonly HashSet<string> seen = new HashSet<string>();
		private static bool loaded;

		private static string File_ { get { return Path.Combine(Paths.ConfigPath, "JuanBerta.Obenseuer.Thief.shops.txt"); } }

		private static void Load()
		{
			loaded = true;
			try
			{
				if (!File.Exists(File_)) return;
				foreach (string l in File.ReadAllLines(File_)) { int i = l.LastIndexOf('='); if (i > 0) days[l.Substring(0, i)] = l.Substring(i + 1); }
			}
			catch (Exception) { }
		}

		private static void Save()
		{
			try
			{
				var lines = new List<string>();
				foreach (var kv in days) lines.Add(kv.Key + "=" + kv.Value);
				File.WriteAllLines(File_, lines.ToArray());
			}
			catch (Exception) { }
		}

		private static bool Matches(string scene, string title)
		{
			string s = (scene ?? "").Replace(' ', '-').ToLowerInvariant();
			foreach (string w in ThiefPlugin.ShopScenes.Value.Split(','))
			{
				string t = w.Trim().Replace(' ', '-').ToLowerInvariant();
				if (t.Length > 0 && s.IndexOf(t, StringComparison.Ordinal) >= 0) return true;
			}
			string n = (title ?? "").ToLowerInvariant();
			if (ThiefPlugin.ShopNames != null)
				foreach (string w in ThiefPlugin.ShopNames.Value.Split(','))
				{
					string t = w.Trim().ToLowerInvariant();
					if (t.Length > 0 && n.IndexOf(t, StringComparison.Ordinal) >= 0) return true;
				}
			return false;
		}

		internal static void Tick()
		{
			if (ThiefPlugin.SellInShops == null || !ThiefPlugin.SellInShops.Value || Time.unscaledTime < next) return;
			next = Time.unscaledTime + 6f;
			if (!SkillHost.InGame || ThiefPlugin.Save == null) return;
			if (!loaded) Load();
			if (TradePanel.instance != null && TradePanel.instance.activeTrade != null) return;
			string today = SkillHost.CurrentDayKey();
			foreach (Trade trade in UnityEngine.Object.FindObjectsOfType<Trade>())
			{
				if (trade == null) continue;
				string scene = trade.gameObject.scene.name ?? "";
				string key = scene + "|" + (string.IsNullOrEmpty(trade.title) ? trade.name : trade.title);
				bool target = Matches(scene, trade.title ?? trade.name);
				if (seen.Add(key)) ThiefPlugin.Log.LogInfo("Item shop seen: " + key + ", sells Thief items: " + target + ".");
				if (!target) continue;
				string last; if (days.TryGetValue(key, out last) && last == today) continue;
				if (Stock(trade)) { days[key] = today; Save(); }
			}
		}

		private static bool Stock(Trade trade)
		{
			try
			{
				Storage st = Traverse.Create(trade).Field("storage").GetValue<Storage>();
				if (st == null || st.Slots == null || st.Slots.Length == 0) return false;
				int added = 0;
				added += Top(st, ThiefPlugin.SetId, ThiefPlugin.StockSets.Value);
				added += Top(st, ThiefPlugin.MasterId, ThiefPlugin.StockMaster.Value);
				added += Top(st, ThiefPlugin.CuttersId, ThiefPlugin.StockCutters.Value);
				added += Top(st, ThiefPlugin.GlovesId, ThiefPlugin.StockGear.Value);
				added += Top(st, ThiefPlugin.ShoesId, ThiefPlugin.StockGear.Value);
				added += Top(st, ThiefPlugin.BagId, ThiefPlugin.StockBag.Value);
				if (added > 0) ThiefPlugin.Log.LogInfo("Thief items stocked at " + trade.gameObject.scene.name + "|" + trade.title + ": " + added + ".");
				return true;
			}
			catch (Exception e) { ThiefPlugin.Log.LogWarning("Thief shop: " + e.Message); return false; }
		}

		private static int Top(Storage st, int id, int want)
		{
			if (want <= 0) return 0;
			int have = Mathf.RoundToInt(st.GetItemAmount(id));
			if (have >= want) return 0;
			Item it = null;
			foreach (Item i in ItemDatabase.database) if (i != null && i.ID == id) { it = i; break; }
			if (it == null) return 0;
			int n = want - have;
			// Only what fits: Storage.AddItem drops whatever doesn't fit on the ground next to the shop (that piled bags and
			// bolt cutters by a full stall every day). A full shop just gets fewer Thief items.
			if (st.Slots == null || st.Slots.Length == 0 || st.Slots[0] == null) return 0;
			int left = st.Slots[0].AddItemAndReturnRemaining(it, n, -1, it.CloneMeta(false, n), dropItems: false);
			return Mathf.Max(0, n - left);
		}
	}
}
