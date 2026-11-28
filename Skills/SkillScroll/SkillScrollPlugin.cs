using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using HarmonyLib;
using SkillsPackMod;
using UnityEngine;
using UnityEngine.UI;

namespace SkillScrollMod
{
	/// <summary>
	/// Skill Scroll: the Character tab lists every skill in a grid that simply keeps growing, so with many skills
	/// (the game's own plus the Skills Pack ones) the last rows fall off the bottom of the panel. This puts the grid in a
	/// scroll view: mouse wheel, drag, and a thin scroll bar that only shows when there is something to scroll to.
	/// </summary>
	[BepInPlugin("JuanBerta.Obenseuer.SkillScroll", "Skill Scroll", "1.0.0")]
	public class SkillScrollPlugin : BaseUnityPlugin
	{
		internal static ConfigEntry<float> WheelSpeed;
		internal static ConfigEntry<bool> ShowBar;
		internal static ConfigEntry<float> BottomMargin;
		internal static BepInEx.Logging.ManualLogSource Log;

		private void Awake()
		{
			if (!SkillsPack.Use("SkillScroll", this)) return;   // Skills Pack: per-skill on/off
			Log = Logger;
			WheelSpeed = Config.Bind("Scrolling", "WheelSpeed", 40f, new ConfigDescription("How far one mouse wheel notch scrolls the skill list.", new AcceptableValueRange<float>(5f, 200f)));
			ShowBar = Config.Bind("Scrolling", "ShowBar", true, "Show a thin scroll bar at the right edge of the skill list when there are more skills than fit.");
			BottomMargin = Config.Bind("Scrolling", "BottomMargin", 14f, new ConfigDescription("Space (in pixels) kept between the last visible row and the bottom edge of the panel.", new AcceptableValueRange<float>(0f, 100f)));
			SafePatch.All(typeof(ScrollHooks), "JuanBerta.Obenseuer.SkillScroll", Logger);
			Logger.LogInfo("Skill Scroll loaded.");
		}
	}

	internal static class ScrollHooks
	{
		private static bool warned;

		[HarmonyPatch(typeof(CharacterPanel), "UpdateSkills")]
		[HarmonyPostfix]
		private static void UpdateSkills_Postfix(CharacterPanel __instance)
		{
			try { Scroller.Ensure(__instance); }
			catch (Exception e) { if (!warned) { warned = true; SkillScrollPlugin.Log.LogWarning("Skill scroll: " + e.Message); } }
		}
	}

	internal static class Scroller
	{
		private static readonly HashSet<int> done = new HashSet<int>();

		internal static void Ensure(CharacterPanel panel)
		{
			if (panel == null || done.Contains(panel.GetInstanceID())) return;
			RectTransform list = Traverse.Create(panel).Field("skillList").GetValue<Transform>() as RectTransform;
			if (list == null || !list.gameObject.activeInHierarchy) return;
			RectTransform parent = list.parent as RectTransform;
			if (parent == null) return;
			if (list.GetComponent<LayoutGroup>() == null)
			{
				done.Add(panel.GetInstanceID());
				SkillScrollPlugin.Log.LogWarning("Skill scroll: the skill list has no layout group, left alone.");
				return;
			}
			LayoutRebuilder.ForceRebuildLayoutImmediate(parent);

			var lc = new Vector3[4];
			list.GetWorldCorners(lc);                      // 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right
			float scale = Mathf.Max(0.01f, list.lossyScale.y);
			float top = lc[1].y, left = lc[0].x, right = lc[2].x;
			float bottom = FrameBottom(list, panel.transform as RectTransform, lc) + SkillScrollPlugin.BottomMargin.Value * scale;
			if (top - bottom < 80f * scale) return;        // the panel is not laid out yet; try again on the next update

			// Viewport: the visible window, from the top of the list down to the bottom edge of the panel.
			var vpGo = new GameObject("SkillViewport", typeof(RectTransform));
			var vp = (RectTransform)vpGo.transform;
			vp.SetParent(parent, false);
			vp.SetSiblingIndex(list.GetSiblingIndex());
			vp.anchorMin = vp.anchorMax = new Vector2(0.5f, 0.5f);
			vp.pivot = new Vector2(0.5f, 0.5f);
			Vector3 a = parent.InverseTransformPoint(new Vector3(left, bottom, lc[0].z));
			Vector3 b = parent.InverseTransformPoint(new Vector3(right, top, lc[0].z));
			vp.sizeDelta = new Vector2(b.x - a.x, b.y - a.y);
			vp.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
			vpGo.AddComponent<LayoutElement>().ignoreLayout = true;   // a layout group on the old parent must not move it
			vpGo.AddComponent<RectMask2D>();
			var catcher = vpGo.AddComponent<Image>();                  // invisible, so the wheel and drag work on gaps too
			catcher.color = new Color(0f, 0f, 0f, 0f);
			catcher.raycastTarget = true;

			// The grid becomes the scrolled content: pinned to the top, as tall as its rows need.
			list.SetParent(vp, false);
			list.anchorMin = new Vector2(0f, 1f);
			list.anchorMax = new Vector2(1f, 1f);
			list.pivot = new Vector2(0.5f, 1f);
			list.anchoredPosition = Vector2.zero;
			list.sizeDelta = new Vector2(0f, list.sizeDelta.y);
			ContentSizeFitter fit = list.GetComponent<ContentSizeFitter>();
			if (fit == null) fit = list.gameObject.AddComponent<ContentSizeFitter>();
			fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
			fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			var sr = vpGo.AddComponent<ScrollRect>();
			sr.viewport = vp;
			sr.content = list;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Clamped;
			sr.scrollSensitivity = SkillScrollPlugin.WheelSpeed.Value;
			sr.inertia = false;

			if (SkillScrollPlugin.ShowBar.Value) AddBar(vp, sr);

			LayoutRebuilder.ForceRebuildLayoutImmediate(list);
			done.Add(panel.GetInstanceID());
			SkillScrollPlugin.Log.LogInfo("Skill scroll: skill list now scrolls (window " + Mathf.RoundToInt(vp.rect.width) + " x " + Mathf.RoundToInt(vp.rect.height) + ", content " + Mathf.RoundToInt(list.rect.height) + " high).");
		}

		// The bottom edge of the dark panel behind the list: of all the background images on this canvas that span the list's
		// width, contain its top corners and reach well below its top, the smallest one (the tightest frame).
		private static float FrameBottom(RectTransform list, RectTransform panelRoot, Vector3[] lc)
		{
			var c = new Vector3[4];
			float best = float.MaxValue, bottom = float.NaN;
			string bestName = null;
			Transform root = list.root;
			foreach (Graphic g in root.GetComponentsInChildren<Graphic>(false))
			{
				if (g == null || g.transform == list || g.transform.IsChildOf(list)) continue;
				var r = g.rectTransform;
				r.GetWorldCorners(c);
				float scale = Mathf.Max(0.01f, r.lossyScale.y);
				if (c[0].y >= lc[1].y - 100f * scale) continue;                       // must reach well below the top of the list
				if (c[1].y < lc[1].y - 1f) continue;                                  // and start at or above it
				if (c[0].x > lc[0].x + 1f || c[2].x < lc[2].x - 1f) continue;         // and span its width
				float area = (c[2].x - c[0].x) * (c[1].y - c[0].y);
				if (area < best) { best = area; bottom = c[0].y; bestName = g.gameObject.name; }
			}
			if (!float.IsNaN(bottom))
			{
				SkillScrollPlugin.Log.LogInfo("Skill scroll: bottom edge taken from '" + bestName + "'.");
				return bottom;
			}
			SkillScrollPlugin.Log.LogWarning("Skill scroll: no background panel found behind the list, using the panel's own bottom edge.");
			if (panelRoot != null)
			{
				panelRoot.GetWorldCorners(c);
				if (c[0].y < lc[1].y) return c[0].y;
			}
			return lc[0].y;
		}
		private static void AddBar(RectTransform vp, ScrollRect sr)
		{
			var barGo = new GameObject("SkillScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
			var bar = (RectTransform)barGo.transform;
			bar.SetParent(vp, false);
			bar.anchorMin = new Vector2(1f, 0f);
			bar.anchorMax = new Vector2(1f, 1f);
			bar.pivot = new Vector2(1f, 0.5f);
			bar.sizeDelta = new Vector2(7f, 0f);
			bar.anchoredPosition = new Vector2(-1f, 0f);
			barGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);

			var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
			var handle = (RectTransform)handleGo.transform;
			handle.SetParent(bar, false);
			handle.anchorMin = Vector2.zero;
			handle.anchorMax = Vector2.one;
			handle.offsetMin = handle.offsetMax = Vector2.zero;
			var handleImg = handleGo.GetComponent<Image>();
			handleImg.color = new Color(0.93f, 0.66f, 0.2f, 0.9f);

			var sb = barGo.GetComponent<Scrollbar>();
			sb.handleRect = handle;
			sb.targetGraphic = handleImg;
			sb.direction = Scrollbar.Direction.BottomToTop;
			sr.verticalScrollbar = sb;
			sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		}
	}
}
