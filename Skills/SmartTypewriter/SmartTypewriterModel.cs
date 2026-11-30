using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartTypewriterMod
{
	/// <summary>
	/// The Smart Typewriter's own look, in the game's worn style: a dark rounded casing with raised sides, an e-ink screen with lines of text,
	/// a small second display, a handle, two triangular switches, a red button, a full keyboard with red corner keys and an amber light.
	/// The mesh was modelled in Blender (SmartTypewriterMeshData.cs) and is loaded at runtime, with small pixelated grime textures made on the spot.
	/// It is scaled to the footprint of the Typewriter it replaces. Front is +Z.
	/// </summary>
	internal static class SmartModel
	{
		// 0 casing, 1 keys, 2 e-ink screen, 3 red corner keys, 4 dark bezel and text, 5 amber light, 6 black rubber/handle/switches, 7 paper label, 8 red button
		private static readonly Color32[] Colors =
		{
			new Color32(58, 64, 61, 255),
			new Color32(201, 193, 170, 255),
			new Color32(143, 155, 134, 255),
			new Color32(150, 43, 34, 255),
			new Color32(28, 26, 24, 255),
			new Color32(224, 144, 42, 255),
			new Color32(24, 23, 22, 255),
			new Color32(207, 197, 168, 255),
			new Color32(168, 40, 31, 255)
		};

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

			Mesh mesh = LoadMesh();
			Bounds m = mesh.bounds;
			float s = Mathf.Min(b.size.x / m.size.x, b.size.z / m.size.z);
			ScaleMesh(mesh, s, flip);
			Vector3 origin = new Vector3(b.center.x, b.min.y, b.center.z);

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

		private static Mesh LoadMesh()
		{
			byte[] d = Convert.FromBase64String(string.Concat(SmartMeshData.Lines));
			int o = 0;
			int V = BitConverter.ToInt32(d, o); o += 4;
			Vector3[] pos = new Vector3[V]; Vector3[] nor = new Vector3[V]; Vector2[] uv = new Vector2[V];
			for (int i = 0; i < V; i++)
			{
				pos[i] = new Vector3(BitConverter.ToInt16(d, o), BitConverter.ToInt16(d, o + 2), BitConverter.ToInt16(d, o + 4)) / SmartMeshData.PositionScale; o += 6;
			}
			for (int i = 0; i < V; i++)
			{
				nor[i] = new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized; o += 3;
			}
			for (int i = 0; i < V; i++)
			{
				uv[i] = new Vector2(BitConverter.ToInt16(d, o), BitConverter.ToInt16(d, o + 2)) / 1000f; o += 4;
			}
			int M = BitConverter.ToInt32(d, o); o += 4;
			int[] counts = new int[M];
			for (int i = 0; i < M; i++) { counts[i] = BitConverter.ToInt32(d, o); o += 4; }
			Mesh mesh = new Mesh();
			mesh.name = "SmartTypewriter_Mesh";
			mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
			mesh.vertices = pos; mesh.normals = nor; mesh.uv = uv;
			mesh.subMeshCount = M;
			for (int i = 0; i < M; i++)
			{
				int[] t = new int[counts[i]];
				for (int k = 0; k < t.Length; k++) { t[k] = BitConverter.ToUInt16(d, o); o += 2; }
				mesh.SetTriangles(t, i);
			}
			mesh.RecalculateBounds();
			return mesh;
		}

		private static void ScaleMesh(Mesh mesh, float s, bool flip)
		{
			Vector3[] v = mesh.vertices; Vector3[] n = mesh.normals;
			for (int i = 0; i < v.Length; i++)
			{
				if (flip) { v[i].x = -v[i].x; v[i].z = -v[i].z; n[i].x = -n[i].x; n[i].z = -n[i].z; }
				v[i] *= s;
			}
			mesh.vertices = v; mesh.normals = n;
			mesh.RecalculateBounds();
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
			t.wrapMode = TextureWrapMode.Repeat;
			float seed = index * 7 + 1;
			Color32[] px = new Color32[N * N];
			for (int j = 0; j < N; j++)
				for (int i = 0; i < N; i++)
				{
					float g = 0.88f + 0.16f * H(i, j, seed);
					float bl = ValueNoise(i / 8f, j / 8f, seed + 3);
					g -= 0.22f * Mathf.Max(0f, bl - 0.45f) * 1.6f;
					if (H(i, Mathf.Floor(j / 2f), seed + 9) > 0.975f) g += 0.14f;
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
			if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);
			if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
			if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
			if ((index == 2 || index == 5) && m.HasProperty("_EmissionColor"))
			{
				m.EnableKeyword("_EMISSION");
				Color e = (Color)Colors[index];
				m.SetColor("_EmissionColor", index == 5 ? e * 0.8f : e * 0.3f);
			}
			return m;
		}
	}
}
