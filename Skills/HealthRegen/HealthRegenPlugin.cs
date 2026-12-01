using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using HarmonyLib;
using SkillsPackMod;
using UnityEngine;

namespace HealthRegenMod
{
	/// <summary>
	/// Health Regen: the game only heals you from items, treatments and some resting activities (they fill a
	/// "health to regenerate" pool). This adds a slow natural recovery on top, all the time, a bit faster while sleeping.
	/// It is applied once per game tick of the health stat (PlayerStatsHealth.UpdateStats, about every game minute),
	/// scaled by the game time that really passed, so waiting and sleeping count fully.
	/// </summary>
	[BepInPlugin("JuanBerta.Obenseuer.HealthRegen", "Health Regen", "1.0.0")]
	public class HealthRegenPlugin : BaseUnityPlugin
	{
		internal static ConfigEntry<float> PerHour, SleepMultiplier, MinSatiety, MinHydration, MaxHealth, MaxTiredness;
		internal static ConfigEntry<bool> NotWhileBleeding, NotWhileDraining;
		internal static BepInEx.Logging.ManualLogSource Log;

		private void Awake()
		{
			if (!SkillsPack.Use("HealthRegen", this)) return;   // Skills Pack: per-skill on/off
			Log = Logger;
			PerHour = Config.Bind("Regeneration", "HealthPerGameHour", 1f, new ConfigDescription("Health points recovered per in-game hour, all the time. 0 = nothing.", new AcceptableValueRange<float>(0f, 30f)));
			SleepMultiplier = Config.Bind("Regeneration", "SleepMultiplier", 2f, new ConfigDescription("Recovery is multiplied by this while you sleep.", new AcceptableValueRange<float>(1f, 10f)));
			MaxHealth = Config.Bind("Regeneration", "StopAt", 100f, new ConfigDescription("Natural recovery stops when your health reaches this value (items and treatments still heal past it).", new AcceptableValueRange<float>(1f, 100f)));
			NotWhileBleeding = Config.Bind("Conditions", "NotWhileBleeding", true, "No natural recovery while you are bleeding.");
			NotWhileDraining = Config.Bind("Conditions", "NotWhileHealthDraining", true, "No natural recovery while the game is taking health away over time (poison, starvation and the like).");
			MinSatiety = Config.Bind("Conditions", "MinSatiety", 20f, new ConfigDescription("No natural recovery when your satiety bar is below this (0 = always).", new AcceptableValueRange<float>(0f, 100f)));
			MinHydration = Config.Bind("Conditions", "MinHydration", 20f, new ConfigDescription("No natural recovery when your hydration bar is below this (0 = always).", new AcceptableValueRange<float>(0f, 100f)));
			MaxTiredness = Config.Bind("Conditions", "MaxTiredness", 90f, new ConfigDescription("No natural recovery when your tiredness (the game's 0-100 value, high = exhausted) is above this (100 = always).", new AcceptableValueRange<float>(0f, 100f)));
			SafePatch.All(typeof(RegenHooks), "JuanBerta.Obenseuer.HealthRegen", Logger);
			Logger.LogInfo("Health Regen loaded.");
		}
	}

	internal static class RegenHooks
	{
		private static bool warned;

		[HarmonyPatch(typeof(PlayerStatsHealth), "UpdateStats")]
		[HarmonyPostfix]
		private static void UpdateStats_Postfix(PlayerStatsHealth __instance)
		{
			try
			{
				PlayerStats ps = PlayerStats.instance;
				if (ps == null || HealthRegenPlugin.PerHour == null || __instance != ps.health) return;
				float rate = HealthRegenPlugin.PerHour.Value;
				if (rate <= 0f) return;
				float hp = __instance.currentStatus;
				if (hp <= 0f || hp >= HealthRegenPlugin.MaxHealth.Value) return;
				if (HealthRegenPlugin.NotWhileBleeding.Value && __instance.Bleeding > 0f) return;
				if (HealthRegenPlugin.NotWhileDraining.Value && __instance.HealthToRegenerate < 0f) return;
				if (100f - ps.hungerAndThirst.Hunger < HealthRegenPlugin.MinSatiety.Value) return;
				if (100f - ps.hungerAndThirst.Thirst < HealthRegenPlugin.MinHydration.Value) return;
				if (ps.tiredness.currentStatus > HealthRegenPlugin.MaxTiredness.Value) return;
				// LocalSeconds still holds the game seconds since the last tick: the game resets it right after this call.
				float hours = Mathf.Max(60, ps.LocalSeconds) / 3600f;
				float add = rate * hours;
				if (WaitingController.instance != null && WaitingController.instance.IsSleeping) add *= HealthRegenPlugin.SleepMultiplier.Value;
				__instance.currentStatus = Mathf.Min(HealthRegenPlugin.MaxHealth.Value, hp + add);
			}
			catch (Exception e)
			{
				if (!warned) { warned = true; HealthRegenPlugin.Log.LogWarning("Health regen: " + e.Message); }
			}
		}
	}
}
