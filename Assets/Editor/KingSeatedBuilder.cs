// 앉은 채 죽은 왕(SM_King_SeatedDead)의 가져오기 설정, 재질 2개, 프리팹을 만든다.
// 메뉴: ProjectEXO/Characters/앉은 왕 프리팹 생성
// 프리팹이 없으면 스크립트 컴파일 직후 한 번 자동 실행된다.
// 결과 기록: <프로젝트>/Logs/KingSeatedBuilder_report.txt
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static class KingSeatedBuilder
    {
        const string Root = "Assets/Art/Characters/King/";
        const string Fbx = Root + "Models/SM_King_SeatedDead.fbx";
        const string Tex = Root + "Textures/T_King_SeatedDead";
        const string MatBody = Root + "Materials/M_King_SeatedDead_Body.mat";
        const string MatFace = Root + "Materials/M_King_SeatedDead_Face.mat";
        const string Prefab = Root + "Prefabs/PF_King_SeatedDead.prefab";

        [InitializeOnLoadMethod]
        static void AutoOnce()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(Fbx) && !File.Exists(Prefab)) Build();
            };
        }

        [MenuItem("ProjectEXO/Characters/앉은 왕 프리팹 생성")]
        public static void Build()
        {
            var log = new StringBuilder();
            log.AppendLine("KingSeatedBuilder " + System.DateTime.Now);
            try
            {
                AssetDatabase.Refresh();
                var mi = AssetImporter.GetAtPath(Fbx) as ModelImporter;
                if (mi == null) log.AppendLine("MISSING model " + Fbx);
                else
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.addCollider = false;
                    mi.importAnimation = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.importBlendShapes = false;
                    mi.animationType = ModelImporterAnimationType.None;
                    mi.isReadable = false;
                    mi.SaveAndReimport();
                    log.AppendLine("model ok");
                }
                SetupTexture(Tex + "_BC.png", TextureImporterType.Default, true, 2048, log);
                SetupTexture(Tex + "_N.png", TextureImporterType.NormalMap, false, 2048, log);
                SetupTexture(Tex + "_MASK.png", TextureImporterType.Default, false, 2048, log);
                SetupTexture(Tex + "_Face_BC.png", TextureImporterType.Default, true, 1024, log);
                AssetDatabase.Refresh();

                var body = BuildMaterial(MatBody, Tex + "_BC.png", Tex + "_N.png", Tex + "_MASK.png", 0f, log);
                var face = BuildMaterial(MatFace, Tex + "_Face_BC.png", null, null, 0.3f, log);

                var mesh = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Mesh>().FirstOrDefault();
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
                if (mesh == null || src == null) log.AppendLine("MISSING mesh");
                else
                {
                    var srcMr = src.GetComponentInChildren<MeshRenderer>();
                    log.AppendLine("src transform rot=" + srcMr.transform.rotation.eulerAngles + " scale=" + srcMr.transform.lossyScale +
                                   " slots=" + string.Join(",", srcMr.sharedMaterials.Select(m => m == null ? "null" : m.name)));
                    var root = new GameObject("PF_King_SeatedDead");
                    try
                    {
                        root.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var mr = root.AddComponent<MeshRenderer>();
                        mr.sharedMaterials = new[] { body, face };
                        PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool ok);
                        var b = mesh.bounds;
                        log.AppendLine("prefab " + (ok ? "ok " : "FAIL ") + Prefab + " bounds center=" + b.center.ToString("F3") + " size=" + b.size.ToString("F3") +
                                       " submeshes=" + mesh.subMeshCount + " verts=" + mesh.vertexCount);
                        for (int i = 0; i < mesh.subMeshCount; i++)
                        {
                            var sm = mesh.GetSubMesh(i);
                            log.AppendLine("submesh " + i + " tris=" + (sm.indexCount / 3) + " center=" + sm.bounds.center.ToString("F3") + " size=" + sm.bounds.size.ToString("F3"));
                        }
                    }
                    finally { Object.DestroyImmediate(root); }
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (System.Exception e) { log.AppendLine("EXCEPTION " + e); }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/KingSeatedBuilder_report.txt", log.ToString(), Encoding.UTF8);
            Debug.Log("[KingSeatedBuilder] 완료\n" + log);
        }

        static void SetupTexture(string path, TextureImporterType type, bool srgb, int max, StringBuilder log)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { log.AppendLine("MISSING texture " + path); return; }
            ti.textureType = type;
            ti.sRGBTexture = type == TextureImporterType.NormalMap ? false : srgb;
            ti.maxTextureSize = max;
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = false;
            ti.SaveAndReimport();
            log.AppendLine("texture ok " + path + " type=" + type + " sRGB=" + ti.sRGBTexture);
        }

        static Material BuildMaterial(string path, string bcPath, string nPath, string maskPath, float smoothness, StringBuilder log)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;
            var bc = AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetTexture("_BaseMap", bc);
            mat.SetTexture("_MainTex", bc);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cull", 2f);
            if (nPath != null)
            {
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nPath));
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (maskPath != null)
            {
                var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
                mat.SetTexture("_MetallicGlossMap", mask);   // R 메탈, A 스무스니스
                mat.SetTexture("_OcclusionMap", mask);       // G AO
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            else mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            log.AppendLine("material ok " + path + " bc=" + (bc != null));
            return mat;
        }
    }
}
