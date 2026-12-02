using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using SkillsPackMod;
using UnityEngine;

namespace ExpectationHudMod
{
	/// <summary>
	/// Expectation HUD: a small separate overlay that shows your expectation level (0-100), a bar and whether it is
	/// rising or falling. It is its own drawing (IMGUI), so it works with the vanilla HUD and with HUD mods such as
	/// UI Overhaul without touching them. Position, size and opacity are settings.
	/// </summary>
	[BepInPlugin("JuanBerta.Obenseuer.ExpectationHud", "Expectation HUD", "1.0.0")]
	public class ExpectationHudPlugin : BaseUnityPlugin
	{
		private ConfigEntry<float> anchorX, anchorY, offsetX, offsetY, scale, opacity;
		private ConfigEntry<bool> showBar, showTrend, showInMenus, showEffect;

		private float shown = -1f, lastSample = -1f, sampleAt, trend;
		private GUIStyle label, small;
		private int fontSize;

		private void Awake()
		{
			if (!SkillsPack.Use("ExpectationHud", this)) return;   // Skills Pack: per-skill on/off
			anchorX = Config.Bind("Position", "AnchorX", 0.5f, new ConfigDescription("Horizontal anchor on the screen: 0 = left edge, 0.5 = middle, 1 = right edge.", new AcceptableValueRange<float>(0f, 1f)));
			anchorY = Config.Bind("Position", "AnchorY", 0f, new ConfigDescription("Vertical anchor on the screen: 0 = top edge, 1 = bottom edge.", new AcceptableValueRange<float>(0f, 1f)));
			offsetX = Config.Bind("Position", "OffsetX", 0f, "Pixels to move it right (negative = left), at 1080p; scales with the screen.");
			offsetY = Config.Bind("Position", "OffsetY", 6f, "Pixels to move it down (negative = up), at 1080p; scales with the screen.");
			scale = Config.Bind("Look", "Scale", 1f, new ConfigDescription("Size of the overlay.", new AcceptableValueRange<float>(0.5f, 3f)));
			opacity = Config.Bind("Look", "Opacity", 0.9f, new ConfigDescription("How solid it is.", new AcceptableValueRange<float>(0.2f, 1f)));
			showBar = Config.Bind("Look", "ShowBar", true, "Show a thin bar under the number.");
			showTrend = Config.Bind("Look", "ShowTrend", true, "Show an arrow while the level is rising or falling.");
			showEffect = Config.Bind("Look", "ShowMoodEffect", true, "Show what the level does to your mood right now (the game adds it to the mood effect of food, drink and activities: negative is easier on you, positive is harder).");
			showInMenus = Config.Bind("Look", "ShowInInventory", false, "Also show it while the inventory or another menu is open.");
			Logger.LogInfo("Expectation HUD loaded.");
		}

		// The pause menu keeps the gameplay HUD "visible", so check that the menu itself is on screen (not faded out or disabled).
		private static PauseMenu pause;
		private static bool PauseMenuShowing()
		{
			try
			{
				if (GameController.instance == null || !GameController.instance.GameIsPaused) return false;
				if (pause == null) pause = UnityEngine.Object.FindObjectOfType<PauseMenu>();
				if (pause == null) return true;
				float a = 1f;
				if (!pause.gameObject.activeInHierarchy) return false;
				for (Transform t = pause.transform; t != null; t = t.parent)
					foreach (CanvasGroup cg in t.GetComponents<CanvasGroup>()) { if (!cg.enabled) continue; a *= cg.alpha; if (cg.ignoreParentGroups) return a > 0.02f; }
				return a > 0.02f;
			}
			catch (Exception) { return false; }
		}

		private static float Level()
		{
			return PlayerStats.instance.mentalHealth.expectationLevel;
		}

		private void Update()
		{
			if (anchorX == null || PlayerStats.instance == null) return;
			try
			{
				float now = Level();
				if (shown < 0f) shown = now;
				shown = Mathf.Lerp(shown, now, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
				if (lastSample < 0f) { lastSample = now; sampleAt = Time.unscaledTime; }
				if (Time.unscaledTime - sampleAt >= 4f)
				{
					float d = now - lastSample;
					trend = Mathf.Abs(d) < 0.02f ? 0f : Mathf.Sign(d);
					lastSample = now; sampleAt = Time.unscaledTime;
				}
			}
			catch (Exception) { }
		}

		private void OnGUI()
		{
			if (anchorX == null || shown < 0f || Event.current.type != EventType.Repaint) return;
			try
			{
				if (PlayerStats.instance == null || GameUIController.instance == null) return;
				if (!showInMenus.Value && GameUIController.instance.IsAnyMenuOpen()) return;
				if (AppDomain.CurrentDomain.GetData("Obenseuer.PocketHud.ShowsExpectations") is bool && (bool)AppDomain.CurrentDomain.GetData("Obenseuer.PocketHud.ShowsExpectations")) return;   // Pocket HUD's list already shows them
				if (PauseMenuShowing() || SaveController.Loading) return;   // it is drawn above the game's own UI, so it must stay off the pause menu and loading screens
				float s = Mathf.Max(1f, Screen.height / 1080f) * scale.Value;
				int fs = Mathf.Max(10, Mathf.RoundToInt(15f * s));
				if (label == null || fontSize != fs)
				{
					fontSize = fs;
					label = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
					small = new GUIStyle(label) { fontSize = Mathf.Max(9, Mathf.RoundToInt(fs * 0.78f)), fontStyle = FontStyle.Normal };
				}
				float level = Level();
				float offset = (-1f + level / 50f) * 1.5f;   // the game's PlayerStatsMentalHealth.expectationOffset
				string text = "EXPECTATIONS " + Mathf.RoundToInt(shown);
				if (showTrend.Value && trend != 0f) text += trend > 0f ? "  ▲" : "  ▼";
				string eff = showEffect.Value ? "mood " + (offset >= 0f ? "+" : "") + offset.ToString("0.00") : null;

				float w = 170f * s, h = (eff != null ? 44f : 30f) * s - (showBar.Value ? 0f : 6f * s);
				float x = Screen.width * anchorX.Value - w * anchorX.Value + offsetX.Value * s / scale.Value * 1f;
				float y = Screen.height * anchorY.Value - h * anchorY.Value + offsetY.Value * s / scale.Value * 1f;
				float a = opacity.Value;
				Color tint = Color.Lerp(new Color(0.55f, 0.82f, 0.62f), new Color(0.95f, 0.62f, 0.35f), Mathf.Clamp01(shown / 100f));
				Color old = GUI.color;
				GUI.color = new Color(0f, 0f, 0f, 0.45f * a);
				GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
				Rect line1 = new Rect(x, y + 2f * s, w, 20f * s);
				GUI.color = new Color(0f, 0f, 0f, 0.8f * a);
				GUI.Label(new Rect(line1.x + 1f, line1.y + 1f, line1.width, line1.height), text, label);
				GUI.color = new Color(tint.r, tint.g, tint.b, a);
				GUI.Label(line1, text, label);
				float by = y + 24f * s;
				if (showBar.Value)
				{
					GUI.color = new Color(1f, 1f, 1f, 0.18f * a);
					GUI.DrawTexture(new Rect(x + 10f * s, by, w - 20f * s, 4f * s), Texture2D.whiteTexture);
					GUI.color = new Color(tint.r, tint.g, tint.b, a);
					GUI.DrawTexture(new Rect(x + 10f * s, by, (w - 20f * s) * Mathf.Clamp01(shown / 100f), 4f * s), Texture2D.whiteTexture);
					by += 7f * s;
				}
				if (eff != null)
				{
					GUI.color = new Color(0.92f, 0.86f, 0.73f, 0.85f * a);
					GUI.Label(new Rect(x, by - 2f * s, w, 16f * s), eff, small);
				}
				GUI.color = old;
			}
			catch (Exception) { }
		}
	}
}
