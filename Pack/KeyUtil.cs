using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using BepInEx.Unity.Mono.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SkillsPackMod
{
	/// <summary>
	/// Hotkey check that does not depend on the keyboard layout. Unity's old Input.GetKeyDown(KeyCode.B) follows the
	/// typed letter, so on a Russian (or other non-Latin) layout the key that is "B" on a US keyboard never fires.
	/// The new Input System reads the physical key position, which is what a key setting like B should mean.
	/// </summary>
	internal static class KeyUtil
	{
		private static bool inputSystemBroken;

		/// <summary>True while the player is typing in a text box (the note editor, a search box...).
		/// Hotkeys must not fire then: Delete, End, Home and Insert are also editing keys.</summary>
		public static bool IsTyping()
		{
			try
			{
				EventSystem es = EventSystem.current;
				GameObject sel = es != null ? es.currentSelectedGameObject : null;
				if (sel == null) return false;
				// Look the input field up by name so this file needs no reference to TextMeshPro; "isFocused" is true only while editing.
				foreach (Component c in sel.GetComponents<Component>())
				{
					if (c == null) continue;
					string n = c.GetType().Name;
					if (n != "TMP_InputField" && n != "InputField") continue;
					var p = c.GetType().GetProperty("isFocused");
					if (p != null && (bool)p.GetValue(c, null)) return true;
				}
			}
			catch (Exception) { }
			return false;
		}

		/// <summary>Like IsDown, but also false while a game menu (inventory, notes, map...) is open.
		/// For keys that only make sense while walking around.</summary>
		public static bool IsDownInGame(KeyboardShortcut s)
		{
			try { if (GameUIController.instance != null && GameUIController.instance.IsAnyMenuOpen()) return false; } catch (Exception) { }
			return IsDown(s);
		}

		public static bool IsDown(KeyboardShortcut s)
		{
			if (IsTyping()) return false;
			try { if (s.IsDown()) return true; } catch (Exception) { }
			if (inputSystemBroken || s.MainKey == KeyCode.None) return false;
			try { return PhysicalDown(s); }
			catch (Exception) { inputSystemBroken = true; return false; }   // Input System missing in this build: legacy check only
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static bool PhysicalDown(KeyboardShortcut s)
		{
			var kb = UnityEngine.InputSystem.Keyboard.current;
			if (kb == null) return false;
			UnityEngine.InputSystem.Key key;
			if (!ToKey(s.MainKey, out key)) return false;
			if (!kb[key].wasPressedThisFrame) return false;
			foreach (KeyCode m in s.Modifiers)
			{
				UnityEngine.InputSystem.Key mk;
				if (!ToKey(m, out mk) || !kb[mk].isPressed) return false;
			}
			return true;
		}

		private static bool ToKey(KeyCode code, out UnityEngine.InputSystem.Key key)
		{
			string n = code.ToString();
			if (n.StartsWith("Alpha")) n = "Digit" + n.Substring(5);
			else if (n == "LeftShift" || n == "RightShift" || n == "LeftControl" || n == "RightControl" || n == "LeftAlt" || n == "RightAlt") { }
			else if (n == "Return") n = "Enter";
			return Enum.TryParse(n, out key);
		}

		/// <summary>Logs the keyboard layout so a "key does nothing" report can be checked against it.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		public static string LayoutName()
		{
			try { var kb = UnityEngine.InputSystem.Keyboard.current; return kb != null ? kb.keyboardLayout : "no keyboard"; }
			catch (Exception) { return "unknown"; }
		}
	}
}
