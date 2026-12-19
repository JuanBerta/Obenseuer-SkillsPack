using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using BepInEx.Unity.Mono.Configuration;
using HarmonyLib;
using SkillsPackMod;
using UnityEngine;

namespace SaunaAssistMod
{
	/// <summary>
	/// Sauna Assist: throws water on the stones for you (auto-löyly), stops before you overheat (overheat guard),
	/// shows the sauna's numbers on screen (HUD) and has a farm mode that keeps the löyly high for Sauna skill XP
	/// for as long as it is safe. It works on the sauna you are standing in, and never on a sauna contest.
	/// </summary>
	[BepInPlugin("JuanBerta.Obenseuer.SaunaAssist", "Sauna Assist", "1.0.0")]
	public class SaunaAssistPlugin : BaseUnityPlugin
	{
		internal static ConfigEntry<bool> AutoLoyly, FarmMode, ShowHud, StoveOffAtLimit;
		internal static ConfigEntry<float> HudLeft, HudTop, StayMinutes, SmartMax;
		internal static ConfigEntry<bool> Smart, LogStove, AutoResume;
		internal static ConfigEntry<float> ResumePercent;
		internal static BepInEx.Logging.ManualLogSource Log;
		internal static ConfigEntry<float> NormalLoyly, FarmLoyly, GuardPercent;
		internal static ConfigEntry<KeyboardShortcut> AutoKey, FarmKey;

		private readonly List<Sauna> saunas = new List<Sauna>();
		private float nextScan, nextTick, flashUntil;
		private Sauna current;
		private float lastOverheat, lastRise = -100f;
		private readonly Dictionary<Sauna, CraftingBase> stoves = new Dictionary<Sauna, CraftingBase>();
		private readonly HashSet<Sauna> stoppedByGuard = new HashSet<Sauna>();
		private string note = "";
		private GUIStyle box, label;

		private void Awake()
		{
			if (!SkillsPack.Use("SaunaAssist", this)) return;   // Skills Pack: per-skill on/off
			AutoLoyly = Config.Bind("Auto-loyly", "Enabled", true, "Throw water on the stones for you while you are in a hot sauna, whenever the loyly is below the level you set.");
			NormalLoyly = Config.Bind("Auto-loyly", "Target", 1.5f, new ConfigDescription("Keep the loyly at about this level. Every effect (less drunk, less addiction, hygiene, Sauna XP) grows with loyly, and so does overheating.", new AcceptableValueRange<float>(0.1f, 10f)));
			Smart = Config.Bind("Auto-loyly", "Smart", true, "Work the loyly out for you: the highest level that still lets you stay StayMinutes before your overheat reaches the guard level. It follows your Sauna skill, the stove's temperature and the overheat you already have. Farm mode and Target are used instead when this is off (farm mode always uses its own target).");
			StayMinutes = Config.Bind("Auto-loyly", "StayMinutes", 30f, new ConfigDescription("Smart mode: how many game minutes you plan to stay in the sauna. A shorter stay allows a higher loyly (more effect per minute).", new AcceptableValueRange<float>(5f, 240f)));
			SmartMax = Config.Bind("Auto-loyly", "SmartMax", 6f, new ConfigDescription("Smart mode never aims above this loyly. Loyly also makes you thirstier (about 3 thirst per minute for each point).", new AcceptableValueRange<float>(0.5f, 15f)));
			Log = Logger;
			LogStove = Config.Bind("Debug", "LogStoveChanges", true, "Write a line to the BepInEx log each time a sauna stove is switched on or off (and by what), when a sauna is loaded or removed, and when a sauna that is on gets colder. Used to find out why a sauna cools down while it is on.");
			SafePatch.All(typeof(SaunaHooks), "JuanBerta.Obenseuer.SaunaAssist", Logger);
			FarmMode = Config.Bind("Skill farming", "Enabled", false, "Farm mode: aim for a much higher loyly, so Sauna skill grows as fast as is safe. The overheat guard still applies.");
			FarmLoyly = Config.Bind("Skill farming", "Target", 4f, new ConfigDescription("The loyly level farm mode aims for.", new AcceptableValueRange<float>(0.5f, 15f)));
			GuardPercent = Config.Bind("Overheat guard", "StopAtPercent", 0.85f, new ConfigDescription("Stop throwing water and warn you once your overheat reaches this share of the level where the heat starts to hurt (that level rises with your Sauna skill). 1 = right at the damage level.", new AcceptableValueRange<float>(0.3f, 1f)));
			StoveOffAtLimit = Config.Bind("Overheat guard", "TurnStoveOffAtLimit", false, "Also switch the stove off when you reach the guard level. The sauna cools down on its own, and you turn the stove back on yourself.");
			AutoResume = Config.Bind("Overheat guard", "TurnStoveBackOn", true, "After the guard switched the stove off, switch it on again when you are back in the sauna and your overheat has dropped to ResumeAtPercent. Only works on a stove the guard switched off, never one you switched off yourself.");
			ResumePercent = Config.Bind("Overheat guard", "ResumeAtPercent", 0.6f, new ConfigDescription("The overheat level (share of your limit) you must be back under before the stove is switched on again. It should be lower than StopAtPercent.", new AcceptableValueRange<float>(0f, 1f)));
			ShowHud = Config.Bind("HUD", "Show", true, "Show the sauna's temperature, loyly and your overheat on screen while you are in a sauna.");
			HudLeft = Config.Bind("HUD", "Left", 1f, new ConfigDescription("Where the sauna box sits, as a percent of the screen width from the left edge.", new AcceptableValueRange<float>(0f, 85f)));
			HudTop = Config.Bind("HUD", "Top", 30f, new ConfigDescription("Where the sauna box sits, as a percent of the screen height from the top. The game's notifications use the top-left corner, so the default is lower down.", new AcceptableValueRange<float>(0f, 85f)));
			AutoKey = Config.Bind("Keys", "ToggleAuto", new KeyboardShortcut(KeyCode.Insert), "Turns auto-loyly on or off. The game and the other mods use most letter and function keys, so these defaults are two that stay free.");
			FarmKey = Config.Bind("Keys", "ToggleFarm", new KeyboardShortcut(KeyCode.End), "Turns farm mode on or off.");
			Logger.LogInfo("Sauna Assist loaded.");
		}

		private void Update()
		{
			if (AutoLoyly == null) return;
			try
			{
				if (KeyUtil.IsDownInGame(AutoKey.Value)) { AutoLoyly.Value = !AutoLoyly.Value; Flash("Auto-löyly " + (AutoLoyly.Value ? "on" : "off")); }
				if (KeyUtil.IsDownInGame(FarmKey.Value)) { FarmMode.Value = !FarmMode.Value; Flash("Farm mode " + (FarmMode.Value ? "on" : "off")); }
				if (Time.unscaledTime < nextTick) return;
				nextTick = Time.unscaledTime + 0.25f;
				Tick();
			}
			catch (Exception) { }
		}

		private void Flash(string text) { note = text; flashUntil = Time.unscaledTime + 2.5f; }

		private void Scan()
		{
			saunas.Clear();
			var contest = new HashSet<Sauna>();
			foreach (var p in FindObjectsOfType<SaunaContestParticipant>()) if (p != null && p.contestSauna != null) contest.Add(p.contestSauna);
			foreach (var s in FindObjectsOfType<Sauna>()) if (s != null && !contest.Contains(s)) saunas.Add(s);
		}

		private static bool Inside(Sauna s) { return Traverse.Create(s).Field("Player").GetValue<PlayerStats>() != null; }

		// Game minutes spent in the sauna you are in (counted by a hook on the sauna's own clock).
		internal static Sauna Active;
		internal static float StayedMinutes;

		/// <summary>
		/// The loyly to keep. Farm mode uses its fixed target. Otherwise, with Smart on, it is worked out from the game's own
		/// overheat formula so that your overheat reaches the guard level just as your planned stay ends:
		///   overheat per minute = Overheatrate * (temperature / OverheatThresholdTemp + loyly * k) - cooldown,
		///   k = Lerp(1, 0.33, (skill - 1) * 0.1)  =>  loyly = ((budget / minutes + cooldown) / Overheatrate - temperature / OverheatThresholdTemp) / k
		/// </summary>
		private static float AimLoyly(PlayerStats ps, Sauna s)
		{
			if (FarmMode.Value) return FarmLoyly.Value;
			if (!Smart.Value || ps == null || s == null) return NormalLoyly.Value;
			try
			{
				int skill = ps.GetSkill(PlayerStats.PlayerSkillType.Sauna);
				float k = Mathf.Lerp(1f, 0.33f, (skill - 1) * 0.1f);
				float budget = Mathf.Max(0f, Limit(ps) * GuardPercent.Value - ps.sauna.Overheat);
				float minutes = Mathf.Max(StayMinutes.Value - StayedMinutes, 5f);
				float heat = Mathf.Max(s.temperature, 60f) / s.OverheatThresholdTemp;
				float aim = ((budget / minutes + ps.sauna.OverheatCooldown) / s.Overheatrate - heat) / k;
				return Mathf.Clamp(aim, 0.3f, SmartMax.Value);
			}
			catch (Exception) { return NormalLoyly.Value; }
		}

		private static float Limit(PlayerStats ps)
		{
			int skill = ps.GetSkill(PlayerStats.PlayerSkillType.Sauna);
			return ps.sauna.OverheatThreshold + ps.sauna.OverheatThesholdPerSkillLevel * (skill - 1);
		}

		// The sauna's stove is a workstation (CraftingBase) that burns fuel and, through its own signals, switches the Sauna on and off.
		// Switching only the Sauna leaves that workstation running (and burning fuel) with the sauna dead, and nothing would ever start the
		// sauna again. So the guard works on the workstation next to the sauna and lets the game's own chain do the rest.
		private CraftingBase StoveOf(Sauna s)
		{
			CraftingBase c;
			if (stoves.TryGetValue(s, out c) && c) return c;
			c = null;
			try
			{
				Transform t = s.transform;
				for (int up = 0; up < 6 && t != null && c == null; up++, t = t.parent)
				{
					float bd = 64f;   // within 8 m of the sauna
					foreach (CraftingBase b in t.GetComponentsInChildren<CraftingBase>(false))
					{
						if (b == null || b.AlwaysOn) continue;
						float d = (b.transform.position - s.transform.position).sqrMagnitude;
						if (d < bd) { bd = d; c = b; }
					}
				}
			}
			catch (Exception) { }
			stoves[s] = c;
			if (LogStove != null && LogStove.Value && Log != null) Log.LogInfo("Sauna stove workstation for " + s.gameObject.name + ": " + (c ? c.gameObject.name + " (On=" + c.On + ")" : "none found, only the sauna itself is switched"));
			return c;
		}

		private void StoveOff(Sauna s)
		{
			CraftingBase c = StoveOf(s);
			try { if (c && c.On) c.Toggle(false); } catch (Exception e) { if (Log != null) Log.LogWarning("Stove off: " + e.Message); }
			if (s.On) s.TurnOff();
			stoppedByGuard.Add(s);
		}

		private bool StoveOn(Sauna s)
		{
			CraftingBase c = StoveOf(s);
			try { if (c && !c.On) c.Toggle(true); } catch (Exception e) { if (Log != null) Log.LogWarning("Stove on: " + e.Message); }
			if (c && !c.On) return false;
			if (!s.On) s.TurnOn();
			return s.On;
		}

		private void Tick()
		{
			PlayerStats ps = PlayerStats.instance;
			if (ps == null || !ps.Active) { current = null; Active = null; return; }
			if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 3f; Scan(); }
			if (current != null && (!current || !Inside(current))) current = null;
			if (current == null) foreach (var s in saunas) if (s && Inside(s)) { current = s; break; }
			if (current == null) { Active = null; return; }
			if (!ReferenceEquals(Active, current)) { Active = current; StayedMinutes = 0f; lastOverheat = ps.sauna.Overheat; lastRise = -100f; }
			// Is the heat really building up right now? The shower and the sleeping spot can sit inside the sauna's area, and the overheat you
			// left with is still high when you come back, so the stove is only switched off while your overheat is going up (not while you
			// cool off, shower or sleep).
			float oh = ps.sauna.Overheat;
			if (oh > lastOverheat + 0.0001f) lastRise = Time.unscaledTime;
			lastOverheat = oh;
			bool sleeping = WaitingController.instance != null && WaitingController.instance.IsSleeping;
			bool heating = !sleeping && Time.unscaledTime - lastRise < 3f;
			float limit = Limit(ps), ratio = limit > 0f ? ps.sauna.Overheat / limit : 0f;
			if (current.On) stoppedByGuard.Remove(current);
			else if (stoppedByGuard.Contains(current))
			{
				// back in the sauna after cooling off: start the stove again
				if (AutoResume.Value && ratio <= ResumePercent.Value && !sleeping)
				{
					stoppedByGuard.Remove(current);
					if (StoveOn(current)) Flash("Overheat guard: stove switched back on");
					else Flash("Overheat guard: could not switch the stove on (no fuel?)");
				}
				return;
			}
			if (!current.On || current.passive) return;
			bool guarded = ratio >= GuardPercent.Value;
			if (guarded && StoveOffAtLimit.Value && heating) { StoveOff(current); Flash("Overheat guard: stove switched off"); }
			if (!AutoLoyly.Value || guarded) return;
			float minTemp = Traverse.Create(current).Field("minimumWorkingTemperature").GetValue<float>();
			float target = AimLoyly(ps, current);
			if (current.temperature > minTemp + 1f && current.löyly < target) current.ThrowWater();
		}

		private void OnGUI()
		{
			if (AutoLoyly == null || !ShowHud.Value) return;
			try
			{
				PlayerStats ps = PlayerStats.instance;
				bool flash = Time.unscaledTime < flashUntil;
				if (!flash && (current == null || ps == null || !current)) return;
				if (box == null)
				{
					box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, padding = new RectOffset(10, 10, 8, 8) };
					label = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
				}
				string t = "";
				if (current != null && current && ps != null)
				{
					float limit = Limit(ps), ratio = limit > 0f ? ps.sauna.Overheat / limit : 0f;
					bool warn = ratio >= GuardPercent.Value;
					string col = ratio >= 1f ? "#ff4040" : warn ? "#ffb030" : "#90e090";
					t += "<b>Sauna</b>  lv " + ps.GetSkill(PlayerStats.PlayerSkillType.Sauna) + "\n";
					t += "Temperature  " + current.temperature.ToString("0") + " °C\n";
					t += "Löyly  " + current.löyly.ToString("0.0") + "  (aim " + (current != null && ps != null ? AimLoyly(ps, current) : NormalLoyly.Value).ToString("0.0") + ")\n";
					t += "Overheat  <color=" + col + ">" + Mathf.RoundToInt(ratio * 100f) + "%</color> of the limit\n";
					t += "Auto-löyly " + (AutoLoyly.Value ? "on" : "off") + (FarmMode.Value ? ", farming" : "");
					if (warn) t += "\n<color=" + col + "><b>Too hot: cool off now</b></color>";
				}
				if (flash) t += (t.Length > 0 ? "\n" : "") + note;
				if (t.Length == 0) return;
				int lines = t.Split('\n').Length;
				float hx = Screen.width * HudLeft.Value / 100f, hy = Screen.height * HudTop.Value / 100f;
				GUI.Box(new Rect(hx, hy, 250, 20 + 21 * lines), "", box);
				GUI.Label(new Rect(hx + 10, hy + 6, 240, 40 + 21 * lines), t, label);
			}
			catch (Exception) { }
		}
	}

	// Counts the game minutes you spend in the sauna, on the sauna's own clock, so Smart mode knows how much of your planned stay is left.
	internal static class SaunaHooks
	{
		private static readonly System.Collections.Generic.Dictionary<Sauna, float> before = new System.Collections.Generic.Dictionary<Sauna, float>();
		private static int coldLogs;

		private static string Who(Sauna s)
		{
			try { return (s != null && s.gameObject != null ? s.gameObject.scene.name + "/" + s.gameObject.name : "destroyed") + " @" + s.GetHashCode().ToString("x"); }
			catch (Exception) { return "?"; }
		}

		private static string State(Sauna s)
		{
			try
			{
				bool timer = Traverse.Create(s).Field("timerActive").GetValue<bool>();
				return "On=" + s.On + " temp=" + s.temperature.ToString("0.0") + " loyly=" + s.löyly.ToString("0.0") + " timerActive=" + timer;
			}
			catch (Exception) { return "?"; }
		}

		private static string Callers()
		{
			try
			{
				var st = new System.Diagnostics.StackTrace(3, false); var sb = new System.Text.StringBuilder();
				int n = 0;
				foreach (var f in st.GetFrames())
				{
					var m = f.GetMethod(); if (m == null) continue;
					sb.Append(sb.Length > 0 ? " < " : "").Append(m.DeclaringType != null ? m.DeclaringType.Name : "?").Append('.').Append(m.Name);
					if (++n >= 7) break;
				}
				return sb.ToString();
			}
			catch (Exception) { return "?"; }
		}

		private static bool Dbg() { return SaunaAssistPlugin.LogStove != null && SaunaAssistPlugin.LogStove.Value && SaunaAssistPlugin.Log != null; }

		[HarmonyPatch(typeof(Sauna), "TurnOff")]
		[HarmonyPrefix]
		private static void Off_Prefix(Sauna __instance)
		{
			if (Dbg() && __instance.On) SaunaAssistPlugin.Log.LogInfo("Sauna stove OFF " + Who(__instance) + " (" + State(__instance) + ") by " + Callers());
		}

		[HarmonyPatch(typeof(Sauna), "TurnOn")]
		[HarmonyPrefix]
		private static void On_Prefix(Sauna __instance)
		{
			if (Dbg() && !__instance.On) SaunaAssistPlugin.Log.LogInfo("Sauna stove ON " + Who(__instance) + " (" + State(__instance) + ") by " + Callers());
		}

		[HarmonyPatch(typeof(Sauna), "OnLoadingGame")]
		[HarmonyPostfix]
		private static void Load_Postfix(Sauna __instance, bool __result)
		{
			if (Dbg()) SaunaAssistPlugin.Log.LogInfo("Sauna loaded " + Who(__instance) + " from save=" + __result + " (" + State(__instance) + ")");
		}

		[HarmonyPatch(typeof(Sauna), "OnDestroy")]
		[HarmonyPrefix]
		private static void Destroy_Prefix(Sauna __instance)
		{
			if (Dbg()) SaunaAssistPlugin.Log.LogInfo("Sauna removed " + Who(__instance) + " (" + State(__instance) + ")");
		}

		[HarmonyPatch(typeof(Sauna), "DeltaSeconds")]
		[HarmonyPrefix]
		private static void Delta_Prefix(Sauna __instance)
		{
			if (Dbg()) before[__instance] = __instance.temperature;
		}

		[HarmonyPatch(typeof(Sauna), "DeltaSeconds")]
		[HarmonyPostfix]
		 private static void Delta_Postfix(Sauna __instance, int sec)
		{
			if (ReferenceEquals(__instance, SaunaAssistPlugin.Active)) SaunaAssistPlugin.StayedMinutes += sec / 60f;
			float was;
			if (Dbg() && __instance.On && before.TryGetValue(__instance, out was) && __instance.temperature < was - 0.01f && coldLogs++ < 30)
				SaunaAssistPlugin.Log.LogInfo("Sauna is ON but got colder " + Who(__instance) + ": " + was.ToString("0.0") + " -> " + __instance.temperature.ToString("0.0") + " over " + sec + " s (" + State(__instance) + ")");
		}
	}
}
