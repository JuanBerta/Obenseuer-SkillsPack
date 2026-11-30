using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartTypewriterMod
{
	/// <summary>
	/// The Smart Typewriter's own look, in the game's worn style: a worn dark casing, yellowed keys with rust-orange corner keys, a handle,
	/// a tilted e-ink screen with lines of text, a small second display, two switches, a red button and an amber light (after a modern e-ink writing machine), with small pixelated grime textures made at runtime. It is built from boxes (no model files)
	/// and scaled to the footprint of the Typewriter it replaces. Front is +Z.
	/// Each part is: centre x,y,z, size x,y,z, tilt around X in degrees, colour index.
	/// </summary>
	internal static class SmartModel
	{
		// 0 casing, 1 keys, 2 e-ink screen, 3 rust-orange corner keys, 4 dark bezel and text, 5 amber light, 6 black rubber, handle and switches, 7 paper label, 8 red button
		private static readonly Color32[] Colors =
		{
			new Color32(70, 70, 63, 255),
			new Color32(198, 189, 163, 255),
			new Color32(143, 155, 134, 255),
			new Color32(176, 82, 42, 255),
			new Color32(28, 26, 24, 255),
			new Color32(224, 144, 42, 255),
			new Color32(24, 23, 22, 255),
			new Color32(207, 197, 168, 255),
			new Color32(156, 42, 34, 255)
		};

		private static readonly float[][] Parts =
		{
			new float[] { 0f, 0.05f, 0f, 1f, 0.1f, 0.86f, 0f, 0f },
			new float[] { 0f, 0.105f, 0.4f, 0.98f, 0.02f, 0.06f, 0f, 0f },
			new float[] { -0.385f, 0.12f, -0.255f, 0.23f, 0.04f, 0.34f, 0f, 0f },
			new float[] { 0.385f, 0.12f, -0.255f, 0.23f, 0.04f, 0.34f, 0f, 0f },
			new float[] { 0f, 0.105f, -0.255f, 0.54f, 0.02f, 0.34f, 0f, 0f },
			new float[] { -0.215f, 0.155f, -0.405f, 0.03f, 0.09f, 0.035f, 0f, 6f },
			new float[] { 0.215f, 0.155f, -0.405f, 0.03f, 0.09f, 0.035f, 0f, 6f },
			new float[] { 0f, 0.21f, -0.405f, 0.46f, 0.026f, 0.035f, 0f, 6f },
			new float[] { 0f, 0.135f, -0.265f, 0.46f, 0.026f, 0.27f, 6f, 4f },
			new float[] { 0f, 0.1495f, -0.2645f, 0.4f, 0.008f, 0.215f, 6f, 2f },
			new float[] { -0.03f, 0.1555f, -0.33f, 0.32f, 0.004f, 0.008f, 6f, 4f },
			new float[] { -0.05f, 0.1555f, -0.294f, 0.28f, 0.004f, 0.008f, 6f, 4f },
			new float[] { -0.02f, 0.1555f, -0.258f, 0.34f, 0.004f, 0.008f, 6f, 4f },
			new float[] { -0.09f, 0.1555f, -0.222f, 0.2f, 0.004f, 0.008f, 6f, 4f },
			new float[] { -0.04f, 0.1555f, -0.186f, 0.3f, 0.004f, 0.008f, 6f, 4f },
			new float[] { 0f, 0.126f, -0.065f, 0.3f, 0.012f, 0.05f, 0f, 4f },
			new float[] { 0f, 0.1335f, -0.065f, 0.27f, 0.004f, 0.03f, 0f, 2f },
			new float[] { -0.07f, 0.1365f, -0.065f, 0.07f, 0.003f, 0.005f, 0f, 4f },
			new float[] { -0.385f, 0.152f, -0.34f, 0.075f, 0.025f, 0.075f, 0f, 8f },
			new float[] { -0.385f, 0.15f, -0.21f, 0.09f, 0.03f, 0.11f, 0f, 6f },
			new float[] { -0.385f, 0.1685f, -0.215f, 0.05f, 0.012f, 0.07f, 0f, 6f },
			new float[] { -0.385f, 0.141f, -0.115f, 0.12f, 0.004f, 0.016f, 0f, 7f },
			new float[] { 0.385f, 0.15f, -0.21f, 0.09f, 0.03f, 0.11f, 0f, 6f },
			new float[] { 0.385f, 0.1685f, -0.215f, 0.05f, 0.012f, 0.07f, 0f, 6f },
			new float[] { 0.385f, 0.141f, -0.115f, 0.12f, 0.004f, 0.016f, 0f, 7f },
			new float[] { -0.44f, 0.012f, -0.36f, 0.1f, 0.024f, 0.1f, 0f, 6f },
			new float[] { -0.44f, 0.012f, 0.36f, 0.1f, 0.024f, 0.1f, 0f, 6f },
			new float[] { 0.44f, 0.012f, -0.36f, 0.1f, 0.024f, 0.1f, 0f, 6f },
			new float[] { 0.44f, 0.012f, 0.36f, 0.1f, 0.024f, 0.1f, 0f, 6f },
			new float[] { 0.39f, 0.121f, 0.405f, 0.025f, 0.01f, 0.025f, 0f, 5f },
			new float[] { -0.4305f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.369f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.3075f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.246f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1845f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.123f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0615f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0615f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.123f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1845f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.246f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3075f, 0.1311f, -0.005f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3997f, 0.1311f, -0.005f, 0.116f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.4151f, 0.129f, 0.068f, 0.0852f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.3382f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2767f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2152f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1537f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0922f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0307f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0307f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0922f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1537f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2152f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2767f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3382f, 0.129f, 0.068f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.4151f, 0.129f, 0.068f, 0.0852f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.4074f, 0.1268f, 0.141f, 0.1006f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.3229f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2614f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1999f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1384f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0769f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0154f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0461f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1076f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1691f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2306f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2921f, 0.1268f, 0.141f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3921f, 0.1268f, 0.141f, 0.1314f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.3921f, 0.1246f, 0.214f, 0.1314f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2921f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2306f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1691f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.1076f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0461f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0154f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.0769f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1384f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1999f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2614f, 0.1246f, 0.214f, 0.0545f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3767f, 0.1246f, 0.214f, 0.1621f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.4228f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 3f },
			new float[] { -0.3459f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.2691f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 1f },
			new float[] { -0.0384f, 0.1224f, 0.287f, 0.3774f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.1922f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.2691f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.3459f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 1f },
			new float[] { 0.4228f, 0.1224f, 0.287f, 0.0699f, 0.026f, 0.063f, 0f, 3f }
		};

		private const float ModelWidth = 1.0f, ModelDepth = 0.88f;

		/// <summary>Replaces the visible meshes of the template with the Smart Typewriter model. False if nothing could be replaced.</summary>
		internal static bool Apply(GameObject root, bool flip)
		{
			List<MeshRenderer> old = new List<MeshRenderer>(root.GetComponentsInChildren<MeshRenderer>(true));
			if (old.Count == 0) return false;
			bool any = false; Bounds b = new Bounds();
			Material template = null;
			foreach (MeshRenderer r in old)
			{
				MeshFilter mf = r.GetComponent<MeshFilter>();
				if (mf == null || mf.sharedMesh == null) continue;
				Bounds mb = mf.sharedMesh.bounds;
				for (int i = 0; i < 8; i++)
				{
					Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
					Vector3 p = root.transform.InverseTransformPoint(r.transform.TransformPoint(c));
					if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
				}
				if (template == null && r.sharedMaterial != null) template = r.sharedMaterial;
			}
			if (!any || b.size.x < 0.05f || b.size.z < 0.05f) return false;

			float s = Mathf.Min(b.size.x / ModelWidth, b.size.z / ModelDepth);
			Vector3 origin = new Vector3(b.center.x, b.min.y, b.center.z);

			Mesh mesh = Build(s, flip);
			Material[] mats = new Material[Colors.Length];
			for (int i = 0; i < mats.Length; i++) mats[i] = MakeMaterial(template, i);

			foreach (MeshRenderer r in old)
			{
				MeshFilter mf = r.GetComponent<MeshFilter>();
				UnityEngine.Object.DestroyImmediate(r);
				if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
			}
			GameObject go = new GameObject("SmartTypewriter_Model");
			go.transform.SetParent(root.transform, false);
			go.transform.localPosition = origin;
			go.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer mr = go.AddComponent<MeshRenderer>();
			mr.sharedMaterials = mats;
			mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
			mr.receiveShadows = true;
			return true;
		}

		private static float H(float a, float b, float s)
		{
			float n = Mathf.Sin(a * 127.1f + b * 311.7f + s * 74.7f) * 43758.5453f;
			return n - Mathf.Floor(n);
		}

		private static float ValueNoise(float u, float v, float s)
		{
			float iu = Mathf.Floor(u), iv = Mathf.Floor(v), fu = u - iu, fv = v - iv;
			float a = H(iu, iv, s), b = H(iu + 1, iv, s), c = H(iu, iv + 1, s), d = H(iu + 1, iv + 1, s);
			float su = fu * fu * (3 - 2 * fu), sv = fv * fv * (3 - 2 * fv);
			return a + (b - a) * su + (c - a) * sv + (a - b - c + d) * su * sv;
		}

		/// <summary>A small hard-edged texture with dirt, blotches and a few scratches, like the game's own low-resolution surfaces.</summary>
		private static Texture2D MakeTexture(Color32 c, int index)
		{
			const int N = 32;
			Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
			t.name = "SmartTypewriter_Tex" + index;
			t.hideFlags = HideFlags.DontUnloadUnusedAsset;
			t.filterMode = FilterMode.Point;
			t.wrapMode = TextureWrapMode.Clamp;
			float seed = index * 7 + 1;
			Color32[] px = new Color32[N * N];
			for (int j = 0; j < N; j++)
				for (int i = 0; i < N; i++)
				{
					float g = 0.86f + 0.2f * H(i, j, seed);
					float bl = ValueNoise(i / 8f, j / 8f, seed + 3);
					g -= 0.28f * Mathf.Max(0f, bl - 0.45f) * 1.6f;
					if (index == 0 && j > N - 6) g -= 0.05f * (j - (N - 6));
					if (H(i, Mathf.Floor(j / 2f), seed + 9) > 0.97f) g += 0.18f;
					float blue = (bl > 0.7f) ? 0.9f : 1f;
					px[j * N + i] = new Color32(
						(byte)Mathf.Clamp(c.r * g, 0f, 255f),
						(byte)Mathf.Clamp(c.g * g, 0f, 255f),
						(byte)Mathf.Clamp(c.b * g * blue, 0f, 255f), 255);
				}
			t.SetPixels32(px);
			t.Apply(false, true);
			return t;
		}

		private static Material MakeMaterial(Material template, int index)
		{
			Material m = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
			m.name = "SmartTypewriter_" + index;
			m.hideFlags = HideFlags.DontUnloadUnusedAsset;
			Texture2D tex = MakeTexture(Colors[index], index);
			if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
			if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
			if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
			if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
			if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
			if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", null);
			if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", null);
			if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", index == 3 ? 0.25f : 0.05f);
			if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
			if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.2f);
			if ((index == 2 || index == 5) && m.HasProperty("_EmissionColor"))
			{
				m.EnableKeyword("_EMISSION");
				Color e = (Color)Colors[index];
				m.SetColor("_EmissionColor", index == 5 ? e * 0.8f : e * 0.3f);
			}
			return m;
		}

		private static Mesh Build(float scale, bool flip)
		{
			List<Vector3> verts = new List<Vector3>(); List<Vector3> norms = new List<Vector3>(); List<Vector2> uvs = new List<Vector2>();
			List<int>[] tris = new List<int>[Colors.Length];
			for (int i = 0; i < tris.Length; i++) tris[i] = new List<int>();
			Vector3[] n = { Vector3.forward, Vector3.back, Vector3.up, Vector3.down, Vector3.right, Vector3.left };
			Vector2[] uv = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
			Quaternion turn = flip ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
			foreach (float[] p in Parts)
			{
				Vector3 c = new Vector3(p[0], p[1], p[2]); Vector3 h = new Vector3(p[3], p[4], p[5]) * 0.5f;
				Quaternion q = Quaternion.Euler(p[6], 0f, 0f);
				List<int> t = tris[(int)p[7]];
				for (int f = 0; f < 6; f++)
				{
					Vector3 nf = n[f];
					Vector3 u = Vector3.Cross(nf, Mathf.Abs(nf.y) > 0.5f ? Vector3.right : Vector3.up).normalized;
					Vector3 v = Vector3.Cross(nf, u);
					int b = verts.Count;
					Vector3[] corners = { nf - u - v, nf + u - v, nf + u + v, nf - u + v };
					for (int k = 0; k < 4; k++)
					{
						verts.Add(turn * (q * Vector3.Scale(corners[k], h) + c) * scale);
						norms.Add(turn * (q * nf));
						uvs.Add(uv[k]);
					}
					Vector3 a = verts[b + 1] - verts[b], d = verts[b + 2] - verts[b];
					if (Vector3.Dot(Vector3.Cross(a, d), norms[b]) >= 0) { t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); }
					else { t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2); }
				}
			}
			Mesh m = new Mesh();
			m.name = "SmartTypewriter_Mesh";
			m.hideFlags = HideFlags.DontUnloadUnusedAsset;
			m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
			m.subMeshCount = Colors.Length;
			for (int i = 0; i < tris.Length; i++) m.SetTriangles(tris[i], i);
			m.RecalculateBounds();
			return m;
		}
	}
}
