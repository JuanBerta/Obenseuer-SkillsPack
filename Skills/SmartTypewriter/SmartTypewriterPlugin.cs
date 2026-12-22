using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using HarmonyLib;
using SkillsPackMod;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace SmartTypewriterMod
{
	/// <summary>
	/// Smart Typewriter (experimental): a better Typewriter workstation. It is a copy of the game's Typewriter furniture
	/// that crafts the same Paperwork recipes, but faster, with better quality and a much lower fail chance (even for the
	/// Forge Certificate recipes). You can sell it in furniture shops and build it from a blueprint you get automatically.
	///
	/// How it works: the game saves furniture and blueprints by an asset path, so the copies are registered under their own
	/// paths and found again when a save loads. Everything is built at runtime, nothing is added to the game files.
	/// </summary>
	[BepInPlugin("JuanBerta.Obenseuer.SmartTypewriter", "Smart Typewriter", "0.1.0")]
	public class SmartTypewriterPlugin : BaseUnityPlugin
	{
		internal const string FurniturePath = "JuanBerta/SmartTypewriter/Furniture";
		internal const string BlueprintPath = "JuanBerta/SmartTypewriter/Blueprint";

		internal static ConfigEntry<float> Quality, FailMultiplier;
		internal static ConfigEntry<int> PriceOC, PriceRM, StockAmount, ProcessMinutes, Simultaneous;
		internal static ConfigEntry<float> MaterialSaving, QualityBonus;
		internal static ConfigEntry<bool> SellInShops, GiveBlueprint, CustomModel, FlipModel;
		internal static ConfigEntry<string> ShopScenes, ExcludeShops;

		internal static Furniture Smart;
		internal static TaskItemBlueprint Blueprint;
		internal static FurnitureShopItemsList SmartList;
		internal static BepInEx.Logging.ManualLogSource Log;

		private static GameObject holder;
		private static bool building;
		private static int attempts;
		private static float nextTry, nextGrant, nextShopScan;
		private static readonly HashSet<string> seenShops = new HashSet<string>();
		private static readonly HashSet<string> seeded = new HashSet<string>();
		private static string SeedFile { get { return Path.Combine(Paths.ConfigPath, "JuanBerta.Obenseuer.SmartTypewriter.shops.txt"); } }

		private void Awake()
		{
			if (!SkillsPack.Use("SmartTypewriter", this)) return;   // Skills Pack: per-module on/off (off by default)
			Log = Logger;
			Quality = Config.Bind("Workstation", "EquipmentQuality", 1.23f, new ConfigDescription("Quality of the Smart Typewriter. The normal Typewriter is 0.6. Crafting time is divided by this, and the quality of what it makes goes up with it. 1.23 = about half the Typewriter's time and twice its quality. Pick a value no other workstation has (the fail chance cut below is applied to stations with exactly this quality).", new AcceptableValueRange<float>(0.7f, 4f)));
			FailMultiplier = Config.Bind("Workstation", "FailChanceMultiplier", 0.25f, new ConfigDescription("Multiplies the base fail chance of recipes made on the Smart Typewriter. 0.25 = a quarter, so Forge Certificate (80% base) fails about 15% of the time before your skill is counted. 1 = no extra cut.", new AcceptableValueRange<float>(0f, 1f)));
			PriceOC = Config.Bind("Shop", "PriceOC", 0, new ConfigDescription("Shop price of the Smart Typewriter in OC. The normal Typewriter costs 400 OC. Leave at 0 to charge only RM.", new AcceptableValueRange<int>(0, 1000000)));
			PriceRM = Config.Bind("Shop", "PriceRM", 12000, new ConfigDescription("Shop price of the Smart Typewriter in RM, the most expensive machine in the game. 0 = no RM price.", new AcceptableValueRange<int>(0, 1000000)));
			QualityBonus = Config.Bind("Workstation", "OutputQualityBonus", 1.5f, new ConfigDescription("Extra multiplier on the quality of what the Smart Typewriter makes (on top of EquipmentQuality). 1 = none. The result is capped at 200% by the game.", new AcceptableValueRange<float>(1f, 5f)));
			Simultaneous = Config.Bind("Workstation", "Simultaneous", 10, new ConfigDescription("How many crafts the Smart Typewriter works on at the same time (the Typewriter does 1).", new AcceptableValueRange<int>(1, 50)));
			MaterialSaving = Config.Bind("Blueprint", "MaterialSaving", 0.2f, new ConfigDescription("Share taken off the blueprint's materials (0.2 = 20% fewer, rounded down; a material needed only once stays at 1).", new AcceptableValueRange<float>(0f, 0.9f)));
			SellInShops = Config.Bind("Shop", "SellInShops", true, "Furniture shops sell the Smart Typewriter (see ShopScenes).");
			StockAmount = Config.Bind("Shop", "StockAmount", 2, new ConfigDescription("How many a shop has in stock after each restock.", new AcceptableValueRange<int>(1, 20)));
			ShopScenes = Config.Bind("Shop", "ShopScenes", "interior-tenement-deekula-c,interior-tenement-deekula-a,interior-bazaar-mallment,interior-bazaar-murju-a", "Furniture shops that stock it, by scene name (comma separated). Default: Mobelmann Furnitures and Jonasson's Shop in the tenement zone, Commercial Furniture Shop and Flea Market in the bazaar. Other furniture shops you can add: interior-tenement-deekula-a (Jonasson's Shop), interior-tenement-general-store (One Stop Shop). Only furniture shops are used, the others in the list are ignored.");
			ExcludeShops = Config.Bind("Shop", "ExcludeShops", "CycleStall", "Shops that never stock it, even when their scene is in ShopScenes (comma separated shop names or titles). CycleStall is the bike stall in the bazaar.");
			GiveBlueprint = Config.Bind("Blueprint", "GiveBlueprint", true, "You get the Smart Typewriter blueprint automatically in game. Building it needs a Typewriter, an Industrial Fuse, 5 Plastic Filament, 5 Copper Wire, 10 Electronic Waste, 1 Computer Parts, 3 Electronic Parts, 4 Electrical Components and Electronics skill 5.");
			ProcessMinutes = Config.Bind("Blueprint", "BuildMinutes", 720, new ConfigDescription("In-game minutes it takes to build one.", new AcceptableValueRange<int>(1, 2000)));
			CustomModel = Config.Bind("Model", "CustomModel", true, "Give the Smart Typewriter its own look (graphite body, copper trim, cream keys, e-ink screen) instead of the normal Typewriter's model. If it ever looks wrong, turn this off.");
			FlipModel = Config.Bind("Model", "FlipModel", true, "Turn the custom model around 180 degrees, if its keyboard faces the wrong way when placed.");
			LoadSeeded();
			SafePatch.All(typeof(Hooks), "JuanBerta.Obenseuer.SmartTypewriter.hooks", Logger);
			Logger.LogInfo("Smart Typewriter (experimental) loaded.");
		}

		private void Update()
		{
			if (Quality == null) return;
			try
			{
				if (Time.unscaledTime < nextTry) return;
				nextTry = Time.unscaledTime + 1f;
				if (Smart == null) { Ensure(); return; }
				if (Time.unscaledTime >= nextShopScan)
				{
					// every few seconds: the furniture shops that are loaded carry our stock list (Special Orders reads it before you ever open the shop)
					nextShopScan = Time.unscaledTime + 5f;
					if (SellInShops.Value) foreach (FurnitureShop fs in UnityEngine.Object.FindObjectsOfType<FurnitureShop>()) EnsureList(fs);
					foreach (manufacturing mf in UnityEngine.Object.FindObjectsOfType<manufacturing>())
					{
						if (mf == null || string.IsNullOrEmpty(mf.ManuName) || mf.ManuName.IndexOf("Smart Typewriter", StringComparison.OrdinalIgnoreCase) < 0) continue;
						if (mf.AllowSimultaneous != Simultaneous.Value)
						{
							Log.LogInfo("Smart Typewriter in the world had " + mf.AllowSimultaneous + " simultaneous crafts, set to " + Simultaneous.Value + ".");
							mf.AllowSimultaneous = Simultaneous.Value;
						}
					}
				}
				if (!GiveBlueprint.Value || Time.unscaledTime < nextGrant) return;
				nextGrant = Time.unscaledTime + 3f;
				GrantBlueprint();
			}
			catch (Exception e) { Log.LogWarning("Update: " + e.Message); }
		}

		// ---- building the copies ----

		internal static bool Ensure()
		{
			if (Smart != null) return true;
			if (building || attempts > 60) return false;
			building = true;
			attempts++;
			try
			{
				Furniture orig = FindTypewriter();
				if (orig == null) { if (attempts == 1 || attempts % 20 == 0) Log.LogInfo("Typewriter furniture not found yet (try " + attempts + ")."); return false; }
				if (orig.prefab == null) { Log.LogWarning("The Typewriter has no prefab; the Smart Typewriter is not built."); attempts = 999; return false; }

				Furniture f = UnityEngine.Object.Instantiate(orig);
				f.hideFlags = HideFlags.DontUnloadUnusedAsset;
				f.name = "Smart Typewriter";
				f.addressableAssetPath = FurniturePath;
				f.id = FurniturePath;
				f.title = "Smart Typewriter";
				f.details = "A Typewriter with a built-in processor. Makes the same paperwork, but faster, with better quality and far fewer failures.";
				f.priceOC = PriceOC.Value;
				f.priceRM = PriceRM.Value;
				f.dismantleItems = new List<Furniture.ReseourceItem>(orig.dismantleItems ?? new List<Furniture.ReseourceItem>());
				AddResource(f.dismantleItems, 35110, 1);   // Computer Parts
				AddResource(f.dismantleItems, 35120, 1);   // Electronic Parts

				// the workstation itself: a copy of the Typewriter's prefab with its own quality, kept inactive so nothing runs until the game places one
				holder = new GameObject("SmartTypewriter_Templates");
				holder.SetActive(false);
				holder.hideFlags = HideFlags.HideAndDontSave;
				UnityEngine.Object.DontDestroyOnLoad(holder);
				GameObject tpl = UnityEngine.Object.Instantiate(orig.prefab, holder.transform);
				tpl.name = "Smart Typewriter";
				foreach (FurniturePlaceable fp in tpl.GetComponentsInChildren<FurniturePlaceable>(true))
					if (fp.furniture == orig || fp.furniture == null) fp.furniture = f;
				int crafting = 0;
				foreach (CraftingBase cb in tpl.GetComponentsInChildren<CraftingBase>(true))
				{
					cb.EquipmentQuality = Quality.Value;
					manufacturing mf = cb as manufacturing;
					if (mf != null) mf.AllowSimultaneous = Simultaneous.Value;
					if (!string.IsNullOrEmpty(cb.ManuName) && cb.ManuName.IndexOf("Smart", StringComparison.OrdinalIgnoreCase) < 0) cb.ManuName = cb.ManuName.Replace("Typewriter", "Smart Typewriter");
					Log.LogInfo("Smart Typewriter crafting part: " + cb.GetType().Name + " on " + cb.gameObject.name + ", simultaneous crafts " + (mf != null ? mf.AllowSimultaneous.ToString() : "n/a (not a manufacturing station)") + ", modifiers " + cb.Modifiers.Count + ".");
					// the certificate recipes need the Special modifier (the Typewriter only has Crude); keep every recipe the Typewriter makes
					if (cb.Modifiers == null) cb.Modifiers = new List<RecipeCondition>();
					if (!cb.Modifiers.Contains(RecipeCondition.Special)) cb.Modifiers.Add(RecipeCondition.Special);
					crafting++;
				}
				foreach (Interactable it in tpl.GetComponentsInChildren<Interactable>(true))
					if (!string.IsNullOrEmpty(it.title) && it.title.IndexOf("Typewriter", StringComparison.OrdinalIgnoreCase) >= 0 && it.title.IndexOf("Smart", StringComparison.OrdinalIgnoreCase) < 0)
						it.title = it.title.Replace("Typewriter", "Smart Typewriter");
				if (CustomModel.Value)
				{
					try { if (!SmartModel.Apply(tpl, FlipModel.Value)) Log.LogWarning("The custom Smart Typewriter model could not be applied; it keeps the Typewriter's look."); }
					catch (Exception e) { Log.LogWarning("Custom model: " + e.Message); }
				}
				f.prefab = tpl;
				// the placement ghost and the shop/inventory display have their own prefabs: give them the same look
				f.previewPrefab = SmartLook(orig.previewPrefab, holder, "Smart Typewriter (preview)");
				f.customDisplayPrefab = SmartLook(orig.customDisplayPrefab, holder, "Smart Typewriter (display)");
				if (orig.alternativePrefabs != null && orig.alternativePrefabs.Length > 0) Log.LogInfo("The Typewriter has " + orig.alternativePrefabs.Length + " alternative prefab(s); they keep the Typewriter look.");
				if (crafting == 0) Log.LogWarning("No crafting component found on the Typewriter prefab: the Smart Typewriter will not be faster.");

				Register(f);
				Smart = f;
				BuildBlueprint(orig);
				// a stock list the shops can carry, so the game restocks it by itself and other mods that read a shop's lists (Special Orders) see it
				SmartList = ScriptableObject.CreateInstance<FurnitureShopItemsList>();
				SmartList.hideFlags = HideFlags.DontUnloadUnusedAsset;
				SmartList.name = "Smart Typewriter stock";
				SmartList.minItemAmount = 1;
				SmartList.maxItemAmount = 2;
				SmartList.maxItemStackAmount = StockAmount.Value + 1;
				SmartList.furnitures = new List<Furniture> { f };
				Log.LogInfo("Smart Typewriter built from \"" + orig.title + "\" (" + orig.addressableAssetPath + ").");
				return true;
			}
			catch (Exception e) { Log.LogError("Could not build the Smart Typewriter: " + e); attempts = 999; return false; }
			finally { building = false; }
		}

		private static Furniture FindTypewriter()
		{
			foreach (Furniture f in Resources.FindObjectsOfTypeAll<Furniture>())
				if (f != null && f != Smart && f.title == "Typewriter" && f.prefab != null && !string.IsNullOrEmpty(f.addressableAssetPath) && f.addressableAssetPath != FurniturePath) return f;
			try
			{
				foreach (var locator in Addressables.ResourceLocators)
					foreach (object key in locator.Keys)
					{
						string s = key as string;
						if (s == null || !s.EndsWith("Typewriter.asset", StringComparison.OrdinalIgnoreCase)) continue;
						Furniture f = Addressables.LoadAssetAsync<ScriptableObject>(s).WaitForCompletion() as Furniture;
						if (f != null && f.title == "Typewriter") return f;
					}
			}
			catch (Exception e) { Log.LogInfo("Addressables lookup: " + e.Message); }
			return null;
		}

		private static void AddResource(List<Furniture.ReseourceItem> list, int itemId, int amount)
		{
			if (ItemDatabase.instance == null || ItemDatabase.instance.FetchItemByID(itemId) == null) return;
			list.Add(new Furniture.ReseourceItem { item = new ItemReference(itemId), amount = amount <= 1 ? amount : Mathf.Max(1, Mathf.FloorToInt(amount * (1f - MaterialSaving.Value) + 0.0001f)) });
		}

		private static void BuildBlueprint(Furniture orig)
		{
			TaskItemBlueprint template = null;
			try
			{
				if (FurnitureBlueprintController.instance != null)
					foreach (TaskItemBlueprint b in FurnitureBlueprintController.instance.GetAllBluePrints()) if (b != null) { template = b; break; }
			}
			catch (Exception) { }
			TaskItemBlueprint bp = template != null ? UnityEngine.Object.Instantiate(template) : (TaskItemBlueprint)ScriptableObject.CreateInstance(typeof(TaskItemBlueprint));
			bp.hideFlags = HideFlags.DontUnloadUnusedAsset;
			bp.name = "Smart Typewriter Blueprint";
			bp.addressableAssetPath = BlueprintPath;
			bp.id = BlueprintPath;
			bp.itemName = "Smart Typewriter";
			bp.itemDetails = "Blueprint: upgrade a Typewriter into a Smart Typewriter.";
			bp.image = Smart.image;
			bp.itemType = TaskItem.Type.Blueprints;
			bp.meta = new List<string>();
			bp.result = Smart;
			bp.Amount = 1;
			bp.processTime = ProcessMinutes.Value;
			bp.skill = PlayerStats.PlayerSkillType.Electronics;
			bp.minimumSkill = 5;
			bp.resourceItems = new List<Furniture.ReseourceItem>();
			// the tooltip reads .item.Item of every entry, so a furniture entry needs an (empty) item reference too, as the game's own blueprints have
			bp.resourceItems.Add(new Furniture.ReseourceItem { furniture = orig, item = new ItemReference((Item)null), amount = 1 });
			AddResource(bp.resourceItems, 10540, 1);   // Industrial Fuse
			AddResource(bp.resourceItems, 14240, 5);   // Plastic Filament (the casing)
			AddResource(bp.resourceItems, 15770, 5);   // Copper Wire
			AddResource(bp.resourceItems, 14300, 10);  // Electronic Waste
			AddResource(bp.resourceItems, 35110, 1);   // Computer Parts
			AddResource(bp.resourceItems, 35120, 3);   // Electronic Parts
			AddResource(bp.resourceItems, 15730, 4);   // Electrical Components
			Blueprint = bp;
		}

		private static GameObject SmartLook(GameObject src, GameObject holder, string name)
		{
			if (src == null) return null;
			try
			{
				GameObject c = UnityEngine.Object.Instantiate(src, holder.transform);
				c.name = name;
				if (CustomModel.Value && !SmartModel.Apply(c, FlipModel.Value)) Log.LogInfo(name + ": no mesh to replace, kept as it is.");
				return c;
			}
			catch (Exception e) { Log.LogWarning(name + ": " + e.Message); return src; }
		}

		private static void Register(Furniture f)
		{
			// saves keep furniture by asset path and look it up through SavedAssets: add ours to its cache so it is found and written as a short reference
			Type t = typeof(SavedAssets);
			var assets = AccessTools.Field(t, "assets").GetValue(null) as Dictionary<string, ScriptableObject>;
			var loaded = AccessTools.Field(t, "loadedAssets").GetValue(null) as HashSet<ScriptableObject>;
			if (assets != null) assets[FurniturePath] = f;
			if (loaded != null) loaded.Add(f);
		}

		private static void GrantBlueprint()
		{
			if (Blueprint == null || TaskItemsManager.instance == null || ItemsUIPanel.instance == null || BuildingSystem.instance == null || PlayerStats.instance == null) return;
			if (Time.timeSinceLevelLoad < 8f) return;
			if (TaskItemsManager.instance.CheckIfPlayerHasTaskItem(Blueprint)) return;
			if (TaskItemsManager.instance.AddTaskItem(Blueprint, 1, false, null, true, "New blueprint")) Log.LogInfo("Smart Typewriter blueprint added.");
		}

		// ---- shops ----

		private static void LoadSeeded()
		{
			try { if (File.Exists(SeedFile)) foreach (string l in File.ReadAllLines(SeedFile)) if (l.Length > 0) seeded.Add(l); }
			catch (Exception) { }
		}

		private static void SaveSeeded()
		{
			try { File.WriteAllLines(SeedFile, new List<string>(seeded).ToArray()); } catch (Exception) { }
		}

		private static bool IsTargetShop(FurnitureShop shop)
		{
			if (!SellInShops.Value || shop == null) return false;
			string scene = (shop.gameObject.scene.name ?? "").Replace(' ', '-');
			foreach (string s in ShopScenes.Value.Split(','))
			{
				string w = s.Trim().Replace(' ', '-');
				if (w.Length > 0 && scene.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return !IsExcluded(shop);
			}
			return false;
		}

		// The scene alone is too broad: one scene can hold several furniture shops (the bike stall is one too).
		private static bool IsExcluded(FurnitureShop shop)
		{
			foreach (string s in ExcludeShops.Value.Split(','))
			{
				string w = s.Trim();
				if (w.Length == 0) continue;
				if (string.Equals(shop.name, w, StringComparison.OrdinalIgnoreCase) || string.Equals(shop.title, w, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		// Older saves already hold a typewriter in an excluded shop's stock: take it out when the shop is read.
		private static void Unstock(FurnitureShop shop)
		{
			try
			{
				if (shop == null || !IsExcluded(shop)) return;
				int n = shop.availableFurnitures.RemoveAll(i => i != null && i.furniture != null && i.furniture.addressableAssetPath == FurniturePath);
				if (n > 0) Log.LogInfo("Smart Typewriter removed from the stock of " + shop.name + ".");
			}
			catch (Exception e) { Log.LogWarning("Unstock: " + e.Message); }
		}

		private static bool HasSmart(List<BuildingSystem.FurnitureInfo> list)
		{
			foreach (BuildingSystem.FurnitureInfo i in list) if (i != null && i.furniture != null && i.furniture.addressableAssetPath == FurniturePath) return true;
			return false;
		}

		private static void EnsureList(FurnitureShop shop)
		{
			try
			{
				if (shop == null) return;
				string tag = shop.gameObject.scene.name + "|" + shop.name;
				bool target = IsTargetShop(shop);
				if (seenShops.Add(tag)) Log.LogInfo("Furniture shop seen: " + tag + " (title \"" + shop.title + "\"), stocks Smart Typewriter: " + target + ", list ready: " + (SmartList != null) + ".");
				if (SmartList == null || !target) return;
				var lists = AccessTools.Field(typeof(FurnitureShop), "itemsLists").GetValue(shop) as List<FurnitureShopItemsList>;
				if (lists == null) { if (seenShops.Add(tag + "#null")) Log.LogWarning("Shop " + tag + " has no itemsLists."); return; }
				if (!lists.Contains(SmartList)) { lists.Add(SmartList); Log.LogInfo("Smart Typewriter stock list added to " + tag + " (" + lists.Count + " lists)."); }
			}
			catch (Exception e) { Log.LogWarning("Shop list: " + e.Message); }
		}

		private static void Stock(FurnitureShop shop, bool onlyIfSeeding)
		{
			try
			{
				if (!IsTargetShop(shop) || !Ensure()) return;
				EnsureList(shop);
				string key = shop.gameObject.scene.name + "|" + shop.name;
				if (onlyIfSeeding)
				{
					// shops of an older save never restocked with our item: add it once per shop
					if (seeded.Contains(key)) return;
					seeded.Add(key); SaveSeeded();
				}
				List<BuildingSystem.FurnitureInfo> list = shop.GetAvailableItems();
				if (list == null || HasSmart(list)) return;
				shop.AddItem(Smart, new BuildingSystem.FurnitureInfo.Meta(), null, StockAmount.Value);
				Log.LogInfo("Smart Typewriter stocked at " + key + ".");
			}
			catch (Exception e) { Log.LogWarning("Stock: " + e.Message); }
		}

		// ---- hooks ----

		internal static class Hooks
		{
			// before a restock: the shop carries our stock list, so the game stocks it itself
			[HarmonyPatch(typeof(FurnitureShop), "UpdateShopItems")]
			[HarmonyPrefix]
			private static void RestockPrefix(FurnitureShop __instance)
			{
				try { if (IsTargetShop(__instance) && Ensure()) EnsureList(__instance); }
				catch (Exception) { }
			}

			// a restock: our item is part of the new stock (and its seed mark is set)
			[HarmonyPatch(typeof(FurnitureShop), "UpdateShopItems")]
			[HarmonyPostfix]
			private static void RestockPostfix(FurnitureShop __instance)
			{
				try
				{
					if (!IsTargetShop(__instance)) return;
					seeded.Add(__instance.gameObject.scene.name + "|" + __instance.name); SaveSeeded();
					Stock(__instance, false);
				}
				catch (Exception) { }
			}

			// opening a shop of an older save: add it once
			[HarmonyPatch(typeof(FurnitureShop), "GetAvailableItems")]
			[HarmonyPostfix]
			private static void ItemsPostfix(FurnitureShop __instance)
			{
				Unstock(__instance);
				Stock(__instance, true);
			}

			// saves find our furniture again
			[HarmonyPatch(typeof(SavedAssets), "GetAsset", new Type[] { typeof(string) })]
			[HarmonyPrefix]
			private static bool GetAssetPrefix(string path, ref ScriptableObject __result)
			{
				if (path != FurniturePath) return true;
				if (!Ensure()) return true;
				__result = Smart;
				return false;
			}

			[HarmonyPatch(typeof(SavableScriptableObject), "LoadFromPath", new Type[0])]
			[HarmonyPrefix]
			private static bool LoadPrefix(SavableScriptableObject __instance, ref ScriptableObject __result)
			{
				string p = __instance != null ? __instance.addressableAssetPath : null;
				if (p != FurniturePath && p != BlueprintPath) return true;
				if (!Ensure()) return true;
				__result = p == FurniturePath ? (ScriptableObject)Smart : Blueprint;
				return __result == null;
			}

			[HarmonyPatch(typeof(SavableScriptableObject), "LoadFromPath", new Type[] { typeof(string) })]
			[HarmonyPrefix]
			private static bool LoadStaticPrefix(string addressableAssetPath, ref ScriptableObject __result)
			{
				if (addressableAssetPath != FurniturePath && addressableAssetPath != BlueprintPath) return true;
				if (!Ensure()) return true;
				__result = addressableAssetPath == FurniturePath ? (ScriptableObject)Smart : Blueprint;
				return __result == null;
			}

			// better quality of the paperwork made on the Smart Typewriter
			[HarmonyPatch(typeof(PlayerStats), "SkillQuality", new Type[] { typeof(PlayerStats.PlayerSkillType), typeof(float), typeof(float), typeof(float), typeof(float), typeof(bool) })]
			[HarmonyPrefix]
			private static void QualityPrefix(ref float equipmentQuality)
			{
				try
				{
					if (Quality != null && QualityBonus != null && Mathf.Abs(equipmentQuality - Quality.Value) < 0.0005f) equipmentQuality *= QualityBonus.Value;
				}
				catch (Exception) { }
			}

			// the extra cut in fail chance, for recipes made on a station with the Smart Typewriter's quality
			[HarmonyPatch(typeof(Recipe), "CurrentFailChance", new Type[] { typeof(float), typeof(PlayerStats.PlayerSkillType), typeof(float), typeof(float), typeof(int) })]
			[HarmonyPrefix]
			private static void FailPrefix(ref float failChance, float equipmentQuality)
			{
				try
				{
					if (Quality != null && Mathf.Abs(equipmentQuality - Quality.Value) < 0.0005f) failChance *= FailMultiplier.Value;
				}
				catch (Exception) { }
			}
		}
	}
}
