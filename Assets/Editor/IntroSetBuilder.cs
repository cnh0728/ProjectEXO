using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ProjectEXO.EditorTools
{
    // 인트로(왕의 침전) 세트를 LV_ART_Gangnyeongjeon 씬에 배치한다.
    // 배치 값은 코드가 아니라 DA_IntroSetLayout.json에서 읽는다. 여러 번 실행해도 같은 결과가 된다.
    [InitializeOnLoad]
    public static class IntroSetBuilder
    {
        private const string MenuPath = "ProjectEXO/Intro/강녕전 인트로 세트 배치";
        private const string LayoutPath = "Assets/Art/Environment/Gangnyeongjeon/Settings/DA_IntroSetLayout.json";
        private const string RequestPath = "Temp/intro_set_request.txt";
        private const string ResultPath = "Temp/intro_set_result.json";
        private const string PreviewDir = "Claude outputs/intro_preview";
        private const string ImportTag = "introset_v1";

        [Serializable] private class PropEntry { public string id; public string asset; public bool existing; public float fromX; public float fromZ; public Vector3 pos; public float rotY; public bool setRot; public float scale; public bool active = true; }
        [Serializable] private class BoxEntry { public string id; public Vector3 center; public Vector3 size; public Color color; public float smoothness; public string material; public string shape; public Color emission; public float emissionIntensity; public bool hidden; }
        [Serializable] private class StaticEntry { public string id; public string model; public string material; public string baseMap; public string normalMap; public string maskMap; public Vector3 pos; public float rotY; public float scale; public float smoothness; public string faceMaterial; public string faceBaseMap; public string faceNormalMap; public float faceSmoothness; public int maxTextureSize; }
        [Serializable] private class LightEntry { public string id; public string attachTo; public float offsetY; public bool atCenter; public Vector3 pos; public Color color; public float intensity; public float range; public bool shadows; }
        [Serializable] private class CharEntry { public string id; public string model; public string bodyMat; public string clothesMat; public string bodyBC; public string bodyN; public string clothesBC; public string clothesN; public string controller; public string clipName; public string blendShape; public Vector3 pos; public float rotY; public float smoothness; public float scale; }
        [Serializable] private class HeroEntry { public string id; public string clothesMat; public string clothesBC; public Vector3 pos; public float rotY; }
        [Serializable] private class HeroSet { public string model; public string animModel; public string texDir; public string matDir; public string controller; public string clipName; public string blendShape; public float smoothness; public HeroEntry[] list; }
        [Serializable] private class CamEntry { public string id; public Vector3 pos; public Vector3 lookAt; public Vector3 up; public float fov; public bool ortho; public float orthoSize; public float near; public int width; public int height; }
        [Serializable] private class EnvEntry { public Color ambient; public float reflectionIntensity; public float directionalIntensity; public Color directionalColor; }
        [Serializable] private class VolumeEntry { public string profile; public float postExposure; public float contrast; public float saturation; public Color colorFilter; public float temperature; public float bloomIntensity; public float bloomThreshold; public float vignette; }
        [Serializable] private class Layout { public string scene; public string rootName; public PropEntry[] props; public BoxEntry[] placeholders; public LightEntry[] lights; public CharEntry sanggung; public HeroSet heroes; public StaticEntry king; public CamEntry sceneCamera; public CamEntry[] previews; public EnvEntry env; public VolumeEntry volume; }
        [Serializable] private class Result { public string status; public List<string> log = new List<string>(); }

        private static double NextPoll;

        static IntroSetBuilder()
        {
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < NextPoll) return;
            NextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestPath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestPath);
            Run();
        }

        [MenuItem(MenuPath)]
        public static void Run()
        {
            Result R = new Result();
            try
            {
                Build(R);
                R.status = "ok";
            }
            catch (Exception Ex)
            {
                R.status = "error";
                R.log.Add("EXCEPTION: " + Ex);
                Debug.LogError($"[{nameof(IntroSetBuilder)}] {Ex}");
            }
            File.WriteAllText(ResultPath, JsonUtility.ToJson(R, true));
        }

        private static void Build(Result R)
        {
            AssetDatabase.Refresh();
            Layout L = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
            Scene Sc = SceneManager.GetSceneByPath(L.scene);
            if (!Sc.isLoaded)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("열린 씬에 저장하지 않은 변경이 있어 " + L.scene + " 을 열지 않았습니다.");
                }
                Sc = EditorSceneManager.OpenScene(L.scene, OpenSceneMode.Single);
            }
            SceneManager.SetActiveScene(Sc);

            GameObject Root = null;
            foreach (GameObject Go in Sc.GetRootGameObjects()) if (Go.name == L.rootName) Root = Go;
            if (Root == null) { Root = new GameObject(L.rootName); SceneManager.MoveGameObjectToScene(Root, Sc); }

            Dictionary<string, GameObject> Placed = new Dictionary<string, GameObject>();

            // 1. 프롭
            foreach (PropEntry E in L.props ?? new PropEntry[0])
            {
                GameObject Go = FindById(Sc, Root, E.id);
                if (Go == null && E.existing) Go = FindNearestInstance(Sc, E);
                if (Go == null && !E.existing)
                {
                    UnityEngine.Object Asset = AssetDatabase.LoadAssetAtPath<GameObject>(E.asset);
                    if (Asset == null) { R.log.Add("MISSING asset " + E.asset); continue; }
                    Go = (GameObject)PrefabUtility.InstantiatePrefab(Asset, Sc);
                    Go.transform.SetParent(Root.transform, true);
                }
                if (Go == null) { R.log.Add("NOT FOUND existing " + E.id); continue; }
                Go.name = E.id;
                Go.transform.position = E.pos;
                if (E.setRot) Go.transform.rotation = Quaternion.Euler(0f, E.rotY, 0f);
                if (E.scale > 0f) Go.transform.localScale = Vector3.one * E.scale;
                Go.SetActive(E.active);
                Placed[E.id] = Go;
                Bounds B = WorldBounds(Go);
                R.log.Add($"PROP {E.id} pos={Go.transform.position} rotY={Go.transform.eulerAngles.y:F0} boundsMin={B.min} boundsMax={B.max}");
            }

            // 2. 임시 상자 (요, 이불, 베개)
            foreach (BoxEntry E in L.placeholders ?? new BoxEntry[0])
            {
                GameObject Go = FindById(Sc, Root, E.id);
                if (Go == null)
                {
                    Go = GameObject.CreatePrimitive(E.shape == "sphere" ? PrimitiveType.Sphere : PrimitiveType.Cube);
                    Collider Col = Go.GetComponent<Collider>();
                    if (Col != null) UnityEngine.Object.DestroyImmediate(Col);
                    Go.name = E.id;
                    Go.transform.SetParent(Root.transform, true);
                }
                Go.transform.position = E.center;
                Go.transform.rotation = Quaternion.identity;
                Go.transform.localScale = E.size;
                Material PhMat = GetOrCreateLit(E.material, E.color, E.smoothness, null, null, false);
                if (E.emissionIntensity > 0f)
                {
                    PhMat.EnableKeyword("_EMISSION");
                    PhMat.SetColor("_EmissionColor", E.emission * E.emissionIntensity);
                    PhMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    Go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                Go.GetComponent<Renderer>().sharedMaterial = PhMat;
                Go.SetActive(!E.hidden);
                Placed[E.id] = Go;
            }

            // 3. 상궁
            if (L.sanggung != null && !string.IsNullOrEmpty(L.sanggung.model)) BuildSanggung(L.sanggung, Sc, Root, Placed, R);

            if (L.heroes != null && !string.IsNullOrEmpty(L.heroes.model)) BuildHeroes(L.heroes, Sc, Root, Placed, R);

            if (L.king != null && !string.IsNullOrEmpty(L.king.model)) BuildStatic(L.king, Sc, Root, Placed, R);

            // 4. 조명
            foreach (LightEntry E in L.lights ?? new LightEntry[0])
            {
                Transform T = Root.transform.Find(E.id);
                GameObject Go = T != null ? T.gameObject : new GameObject(E.id);
                Go.transform.SetParent(Root.transform, true);
                Vector3 P = E.pos;
                if (!string.IsNullOrEmpty(E.attachTo) && Placed.TryGetValue(E.attachTo, out GameObject Target))
                {
                    Bounds B = WorldBounds(Target);
                    P = new Vector3(B.center.x, (E.atCenter ? B.center.y : B.max.y) + E.offsetY, B.center.z);
                }
                Go.transform.position = P;
                Light Li = Go.GetComponent<Light>();
                if (Li == null) Li = Go.AddComponent<Light>();
                Li.type = LightType.Point;
                Li.color = E.color;
                Li.intensity = E.intensity;
                Li.range = E.range;
                Li.shadows = E.shadows ? LightShadows.Soft : LightShadows.None;
                R.log.Add($"LIGHT {E.id} pos={P}");
            }

            // 5. 환경광, 기존 방향광
            if (L.env != null)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = L.env.ambient;
                RenderSettings.reflectionIntensity = L.env.reflectionIntensity;
                RenderSettings.fog = false;
                DynamicGI.UpdateEnvironment();
                foreach (Light Li in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (Li.gameObject.scene != Sc || Li.type != LightType.Directional) continue;
                    Li.intensity = L.env.directionalIntensity;
                    Li.color = L.env.directionalColor;
                    R.log.Add("DIRECTIONAL " + Li.name + " intensity=" + Li.intensity);
                }
            }

            // 6. 포스트 볼륨
            if (L.volume != null && !string.IsNullOrEmpty(L.volume.profile)) BuildVolume(L.volume, Root);

            // 7. 씬 카메라
            if (L.sceneCamera != null && !string.IsNullOrEmpty(L.sceneCamera.id))
            {
                Transform T = Root.transform.Find(L.sceneCamera.id);
                GameObject Go = T != null ? T.gameObject : new GameObject(L.sceneCamera.id);
                Go.transform.SetParent(Root.transform, true);
                Camera Cam = Go.GetComponent<Camera>();
                if (Cam == null) Cam = Go.AddComponent<Camera>();
                ApplyCam(Cam, L.sceneCamera);
            }

            foreach (KeyValuePair<string, GameObject> Kv in Placed)
            {
                foreach (SkinnedMeshRenderer Smr in Kv.Value.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!Smr.name.Contains("Body")) continue;
                    int HeadIdx = -1;
                    for (int i = 0; i < Smr.bones.Length; i++) if (Smr.bones[i] != null && Smr.bones[i].name == "Head") HeadIdx = i;
                    if (HeadIdx < 0) continue;
                    Mesh M = Smr.sharedMesh;
                    Vector3[] Vs = M.vertices; BoneWeight[] Ws = M.boneWeights;
                    Matrix4x4 Bind = M.bindposes[HeadIdx];
                    Bounds Hb = new Bounds(); bool First = true; int Count = 0;
                    for (int i = 0; i < Vs.Length; i++)
                    {
                        BoneWeight W = Ws[i];
                        float Hw = (W.boneIndex0 == HeadIdx ? W.weight0 : 0f) + (W.boneIndex1 == HeadIdx ? W.weight1 : 0f) + (W.boneIndex2 == HeadIdx ? W.weight2 : 0f) + (W.boneIndex3 == HeadIdx ? W.weight3 : 0f);
                        if (Hw < 0.9f) continue;
                        Vector3 Pt = Bind.MultiplyPoint3x4(Vs[i]);
                        if (First) { Hb = new Bounds(Pt, Vector3.zero); First = false; } else Hb.Encapsulate(Pt);
                        Count++;
                    }
                    Vector3 Ls = Smr.bones[HeadIdx].lossyScale;
                    R.log.Add($"HEADSIZE {Kv.Key} verts={Count} boneLocalSize={Hb.size.ToString("F4")} boneLossyScale={Ls.ToString("F4")}");
                }
            }

            EditorSceneManager.MarkSceneDirty(Sc);
            EditorSceneManager.SaveScene(Sc);
            AssetDatabase.SaveAssets();

            // 8. 확인용 그림
            Directory.CreateDirectory(PreviewDir);
            foreach (CamEntry E in L.previews ?? new CamEntry[0])
            {
                try { RenderPreview(E); R.log.Add("PREVIEW " + E.id); }
                catch (Exception Ex) { R.log.Add("PREVIEW FAIL " + E.id + ": " + Ex.Message); }
            }
        }

        private static void BuildSanggung(CharEntry C, Scene Sc, GameObject Root, Dictionary<string, GameObject> Placed, Result R)
        {
            ModelImporter Mi = AssetImporter.GetAtPath(C.model) as ModelImporter;
            if (Mi == null) { R.log.Add("MISSING model " + C.model); return; }
            if (Mi.userData != ImportTag)
            {
                Mi.animationType = ModelImporterAnimationType.Generic;
                Mi.importBlendShapes = true;
                Mi.importAnimation = true;
                Mi.materialImportMode = ModelImporterMaterialImportMode.None;
                ModelImporterClipAnimation[] Clips = Mi.defaultClipAnimations;
                foreach (ModelImporterClipAnimation Clip in Clips) { Clip.loopTime = true; Clip.name = C.clipName; }
                Mi.clipAnimations = Clips;
                Mi.userData = ImportTag;
                Mi.SaveAndReimport();
            }
            SetNormalMap(C.bodyN);
            SetNormalMap(C.clothesN);

            Material BodyMat = GetOrCreateLit(C.bodyMat, Color.white, C.smoothness, C.bodyBC, C.bodyN, false);
            Material ClothesMat = GetOrCreateLit(C.clothesMat, Color.white, C.smoothness, C.clothesBC, C.clothesN, false);

            AnimationClip ClipAsset = null;
            foreach (UnityEngine.Object O in AssetDatabase.LoadAllAssetsAtPath(C.model))
            {
                if (O is AnimationClip Ac && !Ac.name.StartsWith("__preview__")) { ClipAsset = Ac; break; }
            }
            R.log.Add("CLIP " + (ClipAsset != null ? ClipAsset.name + " len=" + ClipAsset.length.ToString("F2") : "none"));

            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(C.controller);
            if (Controller == null && ClipAsset != null)
            {
                EnsureFolder(Path.GetDirectoryName(C.controller).Replace('\\', '/'));
                Controller = AnimatorController.CreateAnimatorControllerAtPath(C.controller);
                Controller.AddMotion(ClipAsset);
            }

            GameObject Go = FindById(Sc, Root, C.id);
            if (Go == null)
            {
                Go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(C.model), Sc);
                Go.name = C.id;
                Go.transform.SetParent(Root.transform, true);
            }
            Go.transform.position = C.pos;
            Go.transform.rotation = Quaternion.Euler(0f, C.rotY, 0f);
            Go.transform.localScale = Vector3.one * (C.scale > 0f ? C.scale : 1f);

            foreach (SkinnedMeshRenderer Smr in Go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool IsClothes = Smr.name.Contains("Clothes");
                Smr.sharedMaterial = IsClothes ? ClothesMat : BodyMat;
                Smr.updateWhenOffscreen = true;
                int Idx = Smr.sharedMesh.GetBlendShapeIndex(C.blendShape);
                if (Idx >= 0) Smr.SetBlendShapeWeight(Idx, 100f);
                R.log.Add($"SMR {Smr.name} verts={Smr.sharedMesh.vertexCount} blendShapes={Smr.sharedMesh.blendShapeCount} seatedIdx={Idx}");
            }

            Animator An = Go.GetComponent<Animator>();
            if (An == null) An = Go.AddComponent<Animator>();
            An.runtimeAnimatorController = Controller;
            An.applyRootMotion = false;
            An.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (ClipAsset != null) ClipAsset.SampleAnimation(Go, 0f);

            Placed[C.id] = Go;
            Bounds B = WorldBounds(Go);
            R.log.Add($"CHAR {C.id} pos={Go.transform.position} boundsMin={B.min} boundsMax={B.max}");
        }

        private static Material HeroMat(HeroSet H, string MatPath, string Bc, string N, string Mask)
        {
            Material Mat = GetOrCreateLit(MatPath, Color.white, H.smoothness, Bc, N, false);
            if (!string.IsNullOrEmpty(Mask))
            {
                TextureImporter Ti = AssetImporter.GetAtPath(Mask) as TextureImporter;
                if (Ti != null && Ti.sRGBTexture) { Ti.sRGBTexture = false; Ti.SaveAndReimport(); }
                Texture2D Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Mask);
                Mat.SetTexture("_MetallicGlossMap", Tex);
                Mat.SetTexture("_OcclusionMap", Tex);
                Mat.SetFloat("_Metallic", 1f);
                Mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                Mat.EnableKeyword("_OCCLUSIONMAP");
                EditorUtility.SetDirty(Mat);
            }
            return Mat;
        }

        private static void BuildHeroes(HeroSet H, Scene Sc, GameObject Root, Dictionary<string, GameObject> Placed, Result R)
        {
            ModelImporter Mi = AssetImporter.GetAtPath(H.model) as ModelImporter;
            if (Mi == null) { R.log.Add("MISSING model " + H.model); return; }
            // 모델 FBX는 T 자세와 블렌드셰이프만 가진다. 동작은 animModel(본만 있는 FBX)에서 가져온다.
            if (!Mi.importBlendShapes || (Mi.clipAnimations != null && Mi.clipAnimations.Length > 0))
            {
                Mi.importBlendShapes = true;
                Mi.clipAnimations = new ModelImporterClipAnimation[0];
                Mi.SaveAndReimport();
            }
            ModelImporter Ai = AssetImporter.GetAtPath(H.animModel) as ModelImporter;
            if (Ai == null) { R.log.Add("MISSING anim " + H.animModel); return; }
            ModelImporterClipAnimation[] Defaults = Ai.defaultClipAnimations;
            bool Need = Ai.clipAnimations == null || Ai.clipAnimations.Length == 0 || Ai.clipAnimations[0].name != H.clipName || !Ai.preserveHierarchy || Ai.animationType != ModelImporterAnimationType.Generic;
            if (Need && Defaults.Length > 0)
            {
                Ai.animationType = ModelImporterAnimationType.Generic;
                Ai.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                Ai.preserveHierarchy = true;
                Ai.importAnimation = true;
                Ai.materialImportMode = ModelImporterMaterialImportMode.None;
                foreach (ModelImporterClipAnimation Clip in Defaults) { Clip.loopTime = true; Clip.name = H.clipName; }
                Ai.clipAnimations = Defaults;
                Ai.SaveAndReimport();
            }
            string T = H.texDir + "/T_Hero_Musa_";
            foreach (string N in new[] { "Body_N", "Clothes_N", "Bell_N", "BellHanger_N" }) SetNormalMap(T + N + ".png");
            Material BodyMat = HeroMat(H, H.matDir + "/M_Hero_Musa_Body.mat", T + "Body_BC.png", T + "Body_N.png", T + "Body_MASK.png");
            Material SashMat = HeroMat(H, H.matDir + "/M_Hero_Musa_Sash.mat", T + "Sash_BC.png", null, null);
            Material BellMat = HeroMat(H, H.matDir + "/M_Hero_Musa_Bell.mat", T + "Bell_BC.png", T + "Bell_N.png", T + "Bell_MASK.png");
            Material HangerMat = HeroMat(H, H.matDir + "/M_Hero_Musa_BellHanger.mat", T + "BellHanger_BC.png", T + "BellHanger_N.png", T + "BellHanger_MASK.png");

            AnimationClip ClipAsset = null;
            foreach (UnityEngine.Object O in AssetDatabase.LoadAllAssetsAtPath(H.animModel))
            {
                if (O is AnimationClip Ac && !Ac.name.StartsWith("__preview__")) { ClipAsset = Ac; break; }
            }
            GameObject AssetGo = AssetDatabase.LoadAssetAtPath<GameObject>(H.model);
            foreach (Transform Tr in AssetGo.GetComponentsInChildren<Transform>(true))
            {
                if (Tr.name == "Hips" || Tr.name == "Head" || Tr.name == "LeftHand" || Tr.name == "LeftFoot") R.log.Add($"HERO ASSETPOSE {Tr.name} pos={Tr.position.ToString("F3")}");
            }
            R.log.Add("HERO ASSET animators=" + AssetGo.GetComponentsInChildren<Animator>(true).Length);
            R.log.Add("HERO CLIP " + (ClipAsset != null ? ClipAsset.name + " len=" + ClipAsset.length.ToString("F2") : "none"));
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(H.controller);
            if (Controller == null && ClipAsset != null)
            {
                EnsureFolder(Path.GetDirectoryName(H.controller).Replace('\\', '/'));
                Controller = AnimatorController.CreateAnimatorControllerAtPath(H.controller);
                Controller.AddMotion(ClipAsset);
            }
            if (Controller != null && ClipAsset != null)
            {
                foreach (ChildAnimatorState St in Controller.layers[0].stateMachine.states) St.state.motion = ClipAsset;
                EditorUtility.SetDirty(Controller);
                foreach (EditorCurveBinding Bd in AnimationUtility.GetCurveBindings(ClipAsset)) { R.log.Add("HERO CLIP PATH " + Bd.path); break; }
            }

            foreach (HeroEntry E in H.list)
            {
                Material ClothesMat = HeroMat(H, E.clothesMat, E.clothesBC, T + "Clothes_N.png", T + "Clothes_MASK.png");
                GameObject Go = FindById(Sc, Root, E.id);
                if (Go == null)
                {
                    Go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(H.model), Sc);
                    Go.name = E.id;
                    Go.transform.SetParent(Root.transform, true);
                }
                Go.transform.position = E.pos;
                Go.transform.rotation = Quaternion.Euler(0f, E.rotY, 0f);
                foreach (SkinnedMeshRenderer Smr in Go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Material[] Mats = Smr.sharedMaterials;
                    string[] Old = new string[Mats.Length];
                    for (int i = 0; i < Mats.Length; i++)
                    {
                        Old[i] = Mats[i] != null ? Mats[i].name : "null";
                        if (Smr.name.Contains("Body")) Mats[i] = BodyMat;
                        else if (Smr.name.Contains("Sash")) Mats[i] = SashMat;
                        else if (Smr.name.Contains("Bells")) Mats[i] = (Old[i].Contains("001") || Old[i].Contains("Hanger")) ? HangerMat : BellMat;
                        else Mats[i] = ClothesMat;
                    }
                    Smr.sharedMaterials = Mats;
                    Smr.updateWhenOffscreen = true;
                    int Idx = Smr.sharedMesh.GetBlendShapeIndex(H.blendShape);
                    if (Idx >= 0) Smr.SetBlendShapeWeight(Idx, 100f);
                    R.log.Add($"HERO SMR {E.id}/{Smr.name} verts={Smr.sharedMesh.vertexCount} shapes={Smr.sharedMesh.blendShapeCount} idx={Idx} oldMats={string.Join(",", Old)}");
                }
                Animator An = Go.GetComponent<Animator>();
                if (An == null) An = Go.AddComponent<Animator>();
                An.runtimeAnimatorController = Controller;
                An.applyRootMotion = false;
                An.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (ClipAsset != null) ClipAsset.SampleAnimation(Go, 0f);
                Placed[E.id] = Go;
                Bounds B = WorldBounds(Go);
                R.log.Add($"HERO {E.id} pos={Go.transform.position} boundsMin={B.min} boundsMax={B.max}");
            }
        }

        private static void BuildVolume(VolumeEntry V, GameObject Root)
        {
            VolumeProfile Profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(V.profile);
            if (Profile == null)
            {
                EnsureFolder(Path.GetDirectoryName(V.profile).Replace('\\', '/'));
                Profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(Profile, V.profile);
            }
            Tonemapping Tm = GetOrAdd<Tonemapping>(Profile);
            Tm.mode.Override(TonemappingMode.ACES);
            ColorAdjustments Ca = GetOrAdd<ColorAdjustments>(Profile);
            Ca.postExposure.Override(V.postExposure);
            Ca.contrast.Override(V.contrast);
            Ca.saturation.Override(V.saturation);
            Ca.colorFilter.Override(V.colorFilter);
            WhiteBalance Wb = GetOrAdd<WhiteBalance>(Profile);
            Wb.temperature.Override(V.temperature);
            Bloom Bl = GetOrAdd<Bloom>(Profile);
            Bl.intensity.Override(V.bloomIntensity);
            Bl.threshold.Override(V.bloomThreshold);
            Vignette Vg = GetOrAdd<Vignette>(Profile);
            Vg.intensity.Override(V.vignette);
            Vg.smoothness.Override(0.4f);
            EditorUtility.SetDirty(Profile);

            Transform T = Root.transform.Find("PP_Intro_Volume");
            GameObject Go = T != null ? T.gameObject : new GameObject("PP_Intro_Volume");
            Go.transform.SetParent(Root.transform, true);
            Volume Vol = Go.GetComponent<Volume>();
            if (Vol == null) Vol = Go.AddComponent<Volume>();
            Vol.isGlobal = true;
            Vol.priority = 20f;
            Vol.sharedProfile = Profile;
        }

        private static T GetOrAdd<T>(VolumeProfile Profile) where T : VolumeComponent
        {
            if (!Profile.TryGet(out T Comp))
            {
                Comp = Profile.Add<T>(false);
                Comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(Comp, Profile);
            }
            EditorUtility.SetDirty(Comp);
            return Comp;
        }

        private static void BuildStatic(StaticEntry C, Scene Sc, GameObject Root, Dictionary<string, GameObject> Placed, Result R)
        {
            ModelImporter Mi = AssetImporter.GetAtPath(C.model) as ModelImporter;
            if (Mi == null) { R.log.Add("MISSING model " + C.model); return; }
            if (Mi.userData != ImportTag)
            {
                Mi.animationType = ModelImporterAnimationType.None;
                Mi.importAnimation = false;
                Mi.materialImportMode = ModelImporterMaterialImportMode.None;
                Mi.addCollider = false;
                Mi.userData = ImportTag;
                Mi.SaveAndReimport();
            }
            AssetDatabase.ImportAsset(C.model, ImportAssetOptions.ForceUpdate);
            if (C.maxTextureSize > 0)
            {
                foreach (string TexPath in new[] { C.baseMap, C.normalMap, C.maskMap })
                {
                    TextureImporter SizeTi = AssetImporter.GetAtPath(TexPath) as TextureImporter;
                    if (SizeTi != null && SizeTi.maxTextureSize != C.maxTextureSize) { SizeTi.maxTextureSize = C.maxTextureSize; SizeTi.SaveAndReimport(); }
                }
            }
            SetNormalMap(C.normalMap);
            TextureImporter MaskTi = AssetImporter.GetAtPath(C.maskMap) as TextureImporter;
            if (MaskTi != null && MaskTi.sRGBTexture) { MaskTi.sRGBTexture = false; MaskTi.SaveAndReimport(); }

            Material Mat = GetOrCreateLit(C.material, Color.white, C.smoothness, C.baseMap, C.normalMap, false);
            Texture2D Mask = AssetDatabase.LoadAssetAtPath<Texture2D>(C.maskMap);
            if (Mask != null)
            {
                Mat.SetTexture("_MetallicGlossMap", Mask);
                Mat.SetTexture("_OcclusionMap", Mask);
                Mat.SetFloat("_Metallic", 0f);
                Mat.SetFloat("_Smoothness", 1f);
                Mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                Mat.EnableKeyword("_OCCLUSIONMAP");
                EditorUtility.SetDirty(Mat);
            }

            GameObject Go = FindById(Sc, Root, C.id);
            if (Go == null)
            {
                Go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(C.model), Sc);
                Go.name = C.id;
                Go.transform.SetParent(Root.transform, true);
            }
            Go.transform.position = C.pos;
            Go.transform.rotation = Quaternion.Euler(0f, C.rotY, 0f);
            Go.transform.localScale = Vector3.one * (C.scale > 0f ? C.scale : 1f);
            Material FaceMat = null;
            if (!string.IsNullOrEmpty(C.faceMaterial))
            {
                SetNormalMap(C.faceNormalMap);
                FaceMat = GetOrCreateLit(C.faceMaterial, Color.white, C.faceSmoothness, C.faceBaseMap, C.faceNormalMap, false);
            }
            foreach (Renderer Rd in Go.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter Mf = Rd.GetComponent<MeshFilter>();
                Mesh Me = Mf != null ? Mf.sharedMesh : null;
                if (FaceMat == null || Me == null || Me.subMeshCount < 2) { Rd.sharedMaterial = Mat; continue; }
                // 얼굴 서브메쉬 = 범위가 가장 작은 것
                int FaceIdx = 0; float Best = float.MaxValue;
                for (int i = 0; i < Me.subMeshCount; i++) { float Sz = Me.GetSubMesh(i).bounds.size.magnitude; if (Sz < Best) { Best = Sz; FaceIdx = i; } }
                Material[] Mats = new Material[Me.subMeshCount];
                for (int i = 0; i < Mats.Length; i++) Mats[i] = i == FaceIdx ? FaceMat : Mat;
                Rd.sharedMaterials = Mats;
                R.log.Add($"STATIC {C.id} submeshes={Me.subMeshCount} faceIndex={FaceIdx} verts={Me.vertexCount}");
            }
            Placed[C.id] = Go;
            Bounds B = WorldBounds(Go);
            R.log.Add($"STATIC {C.id} pos={Go.transform.position} rotY={C.rotY:F0} boundsMin={B.min} boundsMax={B.max}");
        }

        private static Material GetOrCreateLit(string MatPath, Color BaseColor, float Smoothness, string BaseMap, string NormalMap, bool DoubleSided)
        {
            Material Mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (Mat == null)
            {
                EnsureFolder(Path.GetDirectoryName(MatPath).Replace('\\', '/'));
                Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(Mat, MatPath);
            }
            Mat.SetColor("_BaseColor", BaseColor);
            Mat.SetFloat("_Smoothness", Smoothness);
            Mat.SetFloat("_Metallic", 0f);
            if (!string.IsNullOrEmpty(BaseMap)) Mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseMap));
            if (!string.IsNullOrEmpty(NormalMap))
            {
                Mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalMap));
                Mat.EnableKeyword("_NORMALMAP");
            }
            Mat.SetFloat("_Cull", DoubleSided ? 0f : 2f);
            EditorUtility.SetDirty(Mat);
            return Mat;
        }

        private static void SetNormalMap(string TexPath)
        {
            TextureImporter Ti = AssetImporter.GetAtPath(TexPath) as TextureImporter;
            if (Ti == null || Ti.textureType == TextureImporterType.NormalMap) return;
            Ti.textureType = TextureImporterType.NormalMap;
            Ti.SaveAndReimport();
        }

        private static void EnsureFolder(string Folder)
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            string Parent = Path.GetDirectoryName(Folder).Replace('\\', '/');
            EnsureFolder(Parent);
            AssetDatabase.CreateFolder(Parent, Path.GetFileName(Folder));
        }

        private static GameObject FindById(Scene Sc, GameObject Root, string Id)
        {
            foreach (GameObject Go in Sc.GetRootGameObjects()) if (Go.name == Id) return Go;
            Transform T = Root.transform.Find(Id);
            return T != null ? T.gameObject : null;
        }

        private static GameObject FindNearestInstance(Scene Sc, PropEntry E)
        {
            GameObject Best = null;
            float BestDist = 0.35f;
            foreach (GameObject Go in Sc.GetRootGameObjects())
            {
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(Go) != E.asset) continue;
                Vector3 P = Go.transform.position;
                float D = Vector2.Distance(new Vector2(P.x, P.z), new Vector2(E.fromX, E.fromZ));
                if (D < BestDist) { BestDist = D; Best = Go; }
            }
            return Best;
        }

        private static Bounds WorldBounds(GameObject Go)
        {
            Renderer[] Rs = Go.GetComponentsInChildren<Renderer>(true);
            if (Rs.Length == 0) return new Bounds(Go.transform.position, Vector3.zero);
            Bounds B = Rs[0].bounds;
            for (int i = 1; i < Rs.Length; i++) B.Encapsulate(Rs[i].bounds);
            return B;
        }

        private static void ApplyCam(Camera Cam, CamEntry E)
        {
            Vector3 Up = E.up.sqrMagnitude > 0.01f ? E.up : Vector3.up;
            Cam.transform.position = E.pos;
            Cam.transform.rotation = Quaternion.LookRotation((E.lookAt - E.pos).normalized, Up);
            Cam.fieldOfView = E.fov > 0f ? E.fov : 50f;
            Cam.orthographic = E.ortho;
            if (E.ortho) Cam.orthographicSize = E.orthoSize;
            Cam.nearClipPlane = E.near > 0f ? E.near : 0.1f;
            Cam.farClipPlane = 100f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Color.black;
            Cam.allowHDR = true;
            Cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private static void RenderPreview(CamEntry E)
        {
            int W = E.width > 0 ? E.width : 1280;
            int H = E.height > 0 ? E.height : 720;
            GameObject Go = new GameObject("__intro_preview_cam") { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture Rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            Texture2D Tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            try
            {
                Camera Cam = Go.AddComponent<Camera>();
                ApplyCam(Cam, E);
                Cam.targetTexture = Rt;
                UniversalRenderPipeline.SingleCameraRequest Req = new UniversalRenderPipeline.SingleCameraRequest { destination = Rt };
                if (RenderPipeline.SupportsRenderRequest(Cam, Req)) RenderPipeline.SubmitRenderRequest(Cam, Req);
                else Cam.Render();
                RenderTexture Prev = RenderTexture.active;
                RenderTexture.active = Rt;
                Tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                Tex.Apply();
                RenderTexture.active = Prev;
                File.WriteAllBytes(Path.Combine(PreviewDir, E.id + ".jpg"), Tex.EncodeToJPG(88));
                Cam.targetTexture = null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Go);
                Rt.Release();
                UnityEngine.Object.DestroyImmediate(Rt);
                UnityEngine.Object.DestroyImmediate(Tex);
            }
        }
    }
}
