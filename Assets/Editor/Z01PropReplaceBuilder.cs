// Z01 광화문 마당의 블록아웃 프롭(창, 목책, 깃발, 바닥 흩뿌리기)을 VARCO 3D로 만든 에셋으로 바꾼다.
// 값은 모두 Assets/Art/Environment/Gyeongbokgung/Settings/DA_Z01PropLayout.json 에서 읽는다.
// 메뉴: ProjectEXO/Environment/Z01 프롭 교체 (에셋 생성 + 씬 배치)
// Temp/z01prop_request.txt 가 있으면 컴파일 직후 한 번 자동 실행하고 파일을 지운다.
// 결과 기록: <프로젝트>/Logs/Z01PropReplaceBuilder_report.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectEXO.EditorTools
{
    public static class Z01PropReplaceBuilder
    {
        const string Root = "Assets/Art/Environment/Gyeongbokgung/";
        const string LayoutPath = Root + "Settings/DA_Z01PropLayout.json";
        const string RequestPath = "Temp/z01prop_request.txt";
        const string ReportPath = "Logs/Z01PropReplaceBuilder_report.txt";

        [Serializable] class AssetDef { public string name, fbx, tex, mat, prefab; public int maxTex = 1024; public bool multiMesh; public bool keepMaterial; public bool alphaClip; }
        [Serializable] class Expect { public string name; public float[] center; }
        [Serializable] class Inst { public string name, prefab, group; public float[] pos, fwd, up, scale; }
        [Serializable] class Layout
        {
            public string scene, blockoutRoot, zoneObject, newRoot;
            public AssetDef[] assets;
            public string[] disableRenderers;
            public Expect[] expect;
            public Inst[] instances;
        }

        [InitializeOnLoadMethod]
        static void AutoOnce()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(RequestPath)) return;
                File.Delete(RequestPath);
                Run();
            };
        }

        [MenuItem("ProjectEXO/Environment/Z01 프롭 교체 (에셋 생성 + 씬 배치)")]
        public static void Run()
        {
            var log = new StringBuilder();
            log.AppendLine("Z01PropReplaceBuilder " + DateTime.Now);
            try
            {
                AssetDatabase.Refresh();
                var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
                var prefabs = BuildAssets(layout, log);
                PlaceInScene(layout, prefabs, log);
                log.AppendLine("DONE");
            }
            catch (Exception e) { log.AppendLine("EXCEPTION " + e); }
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, log.ToString(), Encoding.UTF8);
            Debug.Log("[Z01PropReplaceBuilder]\n" + log);
        }

        static Dictionary<string, GameObject> BuildAssets(Layout layout, StringBuilder log)
        {
            foreach (var a in layout.assets)
            {
                var mi = AssetImporter.GetAtPath(Root + a.fbx) as ModelImporter;
                if (mi == null) { log.AppendLine("MISSING model " + a.fbx); continue; }
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.addCollider = false;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.isReadable = false;
                mi.SaveAndReimport();
                if (a.keepMaterial) continue;
                SetupTexture(Root + a.tex + "_BC.png", TextureImporterType.Default, true, a.maxTex, log, a.alphaClip);
                if (a.alphaClip) continue;
                SetupTexture(Root + a.tex + "_N.png", TextureImporterType.NormalMap, false, a.maxTex, log);
                SetupTexture(Root + a.tex + "_MASK.png", TextureImporterType.Default, false, a.maxTex, log);
            }
            AssetDatabase.Refresh();

            var result = new Dictionary<string, GameObject>();
            foreach (var a in layout.assets)
            {
                var mat = a.keepMaterial ? AssetDatabase.LoadAssetAtPath<Material>(Root + a.mat) : BuildMaterial(a, log);
                if (mat == null) { log.AppendLine("MISSING material " + a.mat); continue; }
                var go = BuildPrefab(a, mat, log);
                if (go != null) result[Path.GetFileNameWithoutExtension(a.prefab)] = go;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return result;
        }

        static void SetupTexture(string path, TextureImporterType type, bool srgb, int maxSize, StringBuilder log, bool alpha = false)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { log.AppendLine("MISSING texture " + path); return; }
            ti.textureType = type;
            ti.sRGBTexture = type != TextureImporterType.NormalMap && srgb;
            ti.maxTextureSize = maxSize;
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = alpha;
            ti.SaveAndReimport();
        }

        static Material BuildMaterial(AssetDef a, StringBuilder log)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            string path = Root + a.mat;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;

            var bc = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + a.tex + "_BC.png");
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + a.tex + "_N.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + a.tex + "_MASK.png");
            if (a.alphaClip)
            {
                mat.SetTexture("_BaseMap", bc);
                mat.SetTexture("_MainTex", bc);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.45f);
                mat.SetFloat("_Cull", 0f);
                mat.SetFloat("_Smoothness", 0.05f);
                mat.SetFloat("_Metallic", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = 2450;
                EditorUtility.SetDirty(mat);
                log.AppendLine("material(alpha clip) " + a.mat + " bc=" + (bc != null));
                return mat;
            }
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetTexture("_BaseMap", bc);
            mat.SetTexture("_MainTex", bc);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", n);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.enableInstancing = true;
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);
            log.AppendLine("material " + a.mat + " bc=" + (bc != null) + " n=" + (n != null) + " mask=" + (mask != null));
            return mat;
        }

        static GameObject BuildPrefab(AssetDef a, Material mat, StringBuilder log)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Root + a.fbx).OfType<Mesh>().OrderBy(m => m.name).ToList();
            if (meshes.Count == 0) { log.AppendLine("MISSING mesh " + a.fbx); return null; }
            const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            string prefabPath = Root + a.prefab;
            Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                int tris = 0;
                if (a.multiMesh)
                {
                    foreach (var m in meshes)
                    {
                        var c = new GameObject(m.name);
                        c.transform.SetParent(root.transform, false);
                        AddRenderer(c, m, mat, flags);
                        if (a.alphaClip) c.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        tris += m.triangles.Length / 3;
                    }
                }
                else
                {
                    AddRenderer(root, meshes[0], mat, flags);
                    tris = meshes[0].triangles.Length / 3;
                }
                GameObjectUtility.SetStaticEditorFlags(root, flags);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool ok);
                log.AppendLine("prefab " + (ok ? "ok " : "FAIL ") + a.prefab + " meshes=" + meshes.Count + " tris=" + tris +
                               " size=" + meshes[0].bounds.size.ToString("F2"));
                return saved;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void AddRenderer(GameObject go, Mesh mesh, Material mat, StaticEditorFlags flags)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.receiveGI = ReceiveGI.LightProbes;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
        }

        static void PlaceInScene(Layout layout, Dictionary<string, GameObject> prefabs, StringBuilder log)
        {
            var scene = SceneManager.GetSceneByPath(layout.scene);
            bool openedHere = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(layout.scene, OpenSceneMode.Additive);
                openedHere = true;
            }
            else if (scene.isDirty) log.AppendLine("NOTE scene had unsaved changes before this run; they are saved together");

            var roots = scene.GetRootGameObjects();
            var bo = roots.FirstOrDefault(r => r.name == layout.blockoutRoot);
            var zone = bo != null ? bo.transform.Find(layout.zoneObject) : null;
            if (zone == null) { log.AppendLine("MISSING " + layout.blockoutRoot + "/" + layout.zoneObject); return; }

            // 1. 기존 프롭: 렌더러만 끈다 (콜라이더는 그대로 두어 이동 판정이 바뀌지 않게 한다)
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in zone) byName[t.name] = t;
            int off = 0;
            foreach (var n in layout.disableRenderers)
            {
                if (!byName.TryGetValue(n, out var t)) { log.AppendLine("MISSING old object " + n); continue; }
                var mr = t.GetComponent<MeshRenderer>();
                if (mr == null) { log.AppendLine("NO renderer " + n); continue; }
                var ex = layout.expect.FirstOrDefault(e => e.name == n);
                if (ex != null)
                {
                    var c = mr.bounds.center;
                    var d = c - new Vector3(ex.center[0], ex.center[1], ex.center[2]);
                    log.AppendLine("check " + n + " center=" + c.ToString("F2") + " diff=" + d.magnitude.ToString("F3") + (d.magnitude > 0.05f ? "  <-- MISMATCH" : ""));
                }
                Undo.RecordObject(mr, "Z01 prop replace");
                mr.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
                off++;
            }
            log.AppendLine("old renderers disabled " + off + "/" + layout.disableRenderers.Length);

            // 2. 새 프롭
            var old = roots.FirstOrDefault(r => r.name == layout.newRoot);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var newRoot = new GameObject(layout.newRoot);
            SceneManager.MoveGameObjectToScene(newRoot, scene);
            var groups = new Dictionary<string, Transform>();
            int placed = 0;
            foreach (var i in layout.instances)
            {
                if (!prefabs.TryGetValue(i.prefab, out var pf) || pf == null)
                {
                    pf = AssetDatabase.FindAssets(i.prefab + " t:Prefab", new[] { Root + "Prefabs" })
                        .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                        .FirstOrDefault(p => p != null && p.name == i.prefab);
                    prefabs[i.prefab] = pf;
                }
                if (pf == null) { log.AppendLine("MISSING prefab " + i.prefab); continue; }
                if (!groups.TryGetValue(i.group, out var g2))
                {
                    var gg = new GameObject(i.group);
                    gg.transform.SetParent(newRoot.transform, false);
                    g2 = gg.transform;
                    groups[i.group] = g2;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, scene);
                go.name = i.name;
                go.transform.SetParent(g2, false);
                go.transform.position = new Vector3(i.pos[0], i.pos[1], i.pos[2]);
                go.transform.rotation = Quaternion.LookRotation(new Vector3(i.fwd[0], i.fwd[1], i.fwd[2]), new Vector3(i.up[0], i.up[1], i.up[2]));
                go.transform.localScale = new Vector3(i.scale[0], i.scale[1], i.scale[2]);
                placed++;
            }
            log.AppendLine("instances placed " + placed + "/" + layout.instances.Length);
            foreach (var g in groups) log.AppendLine("  group " + g.Key + " " + g.Value.childCount);

            EditorSceneManager.MarkSceneDirty(scene);
            bool savedOk = EditorSceneManager.SaveScene(scene);
            log.AppendLine("scene saved " + savedOk + " " + layout.scene);
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
