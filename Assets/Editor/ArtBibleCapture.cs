using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ProjectEXO.EditorTools
{
    // 아트 바이블 문서용 캡쳐 도구. 씬과 에셋은 저장하지 않고 이미지 파일만 Claude outputs/artbible에 만든다.
    [InitializeOnLoad]
    public static class ArtBibleCapture
    {
        private const string RequestPath = "Temp/artbible_request.txt";
        private const string JobPath = "Claude outputs/artbible/job.json";
        private const string ResultPath = "Claude outputs/artbible/result.json";
        private const string OutDir = "Claude outputs/artbible";

        [Serializable] private class Shot { public string id; public Vector3 pos; public Vector3 lookAt; public float fov; public bool ortho; public float orthoSize; public float far; public int width; public int height; public bool noPost; }
        [Serializable] private class AssetShot { public string id; public string path; public float yaw; public float pitch; public float fov; public int width; public int height; public float margin; public Color bg; public float light; public string hide; public string only; public Vector3 boxCenter; public Vector3 boxSize; public bool list; }
        [Serializable] private class Job { public string scene; public string[] additive; public string[] probe; public bool listRoots; public bool probeEnv; public Shot[] shots; public AssetShot[] assets; public bool restore; }
        [Serializable] private class Result { public string status; public List<string> log = new List<string>(); }

        private static double NextPoll;

        static ArtBibleCapture()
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

        private static void Run()
        {
            Result R = new Result();
            try
            {
                Job J = JsonUtility.FromJson<Job>(File.ReadAllText(JobPath));
                Directory.CreateDirectory(OutDir);
                bool AnyDirty = false;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene S = SceneManager.GetSceneAt(i);
                    if (S.isDirty) AnyDirty = true;
                    R.log.Add("SCENE " + S.path + " dirty=" + S.isDirty + " loaded=" + S.isLoaded + " active=" + (S == SceneManager.GetActiveScene()));
                }

                SceneSetup[] Prev = null;
                if (!string.IsNullOrEmpty(J.scene) && !IsLoaded(J.scene))
                {
                    if (AnyDirty)
                    {
                        R.status = "DIRTY";
                        R.log.Add("저장하지 않은 씬이 있어 씬을 바꾸지 않았다");
                        File.WriteAllText(ResultPath, JsonUtility.ToJson(R, true));
                        return;
                    }
                    Prev = EditorSceneManager.GetSceneManagerSetup();
                    EditorSceneManager.OpenScene(J.scene, OpenSceneMode.Single);
                    R.log.Add("OPENED " + J.scene);
                    foreach (string A in J.additive ?? new string[0])
                    {
                        if (IsLoaded(A)) continue;
                        EditorSceneManager.OpenScene(A, OpenSceneMode.Additive);
                        R.log.Add("OPENED+ " + A);
                    }
                }

                if (J.listRoots) ListRoots(R);
                if (J.probeEnv) ProbeEnv(R);
                foreach (string P in J.probe ?? new string[0]) Probe(P, R);

                foreach (Shot E in J.shots ?? new Shot[0])
                {
                    try { RenderShot(E); R.log.Add("SHOT " + E.id); }
                    catch (Exception Ex) { R.log.Add("SHOT FAIL " + E.id + ": " + Ex.Message); }
                }
                foreach (AssetShot E in J.assets ?? new AssetShot[0])
                {
                    try { RenderAsset(E, R); }
                    catch (Exception Ex) { R.log.Add("ASSET FAIL " + E.id + ": " + Ex.Message); }
                }

                if (Prev != null && J.restore && Prev.Length > 0)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(Prev);
                    R.log.Add("RESTORED");
                }
                R.status = "OK";
            }
            catch (Exception Ex)
            {
                R.status = "FAIL";
                R.log.Add(Ex.ToString());
            }
            File.WriteAllText(ResultPath, JsonUtility.ToJson(R, true));
        }

        private static bool IsLoaded(string ScenePath)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene S = SceneManager.GetSceneAt(i);
                if (S.isLoaded && S.path == ScenePath) return true;
            }
            return false;
        }

        private static string V(Vector3 P)
        {
            return "(" + P.x.ToString("F1") + ", " + P.y.ToString("F1") + ", " + P.z.ToString("F1") + ")";
        }

        private static bool TryBounds(GameObject Go, out Bounds B)
        {
            B = new Bounds(Go.transform.position, Vector3.zero);
            bool Has = false;
            foreach (Renderer Rn in Go.GetComponentsInChildren<Renderer>(false))
            {
                if (!Rn.enabled || Rn is ParticleSystemRenderer || Rn is TrailRenderer || Rn is LineRenderer) continue;
                if (!Has) { B = Rn.bounds; Has = true; }
                else B.Encapsulate(Rn.bounds);
            }
            return Has;
        }

        private static void ListRoots(Result R)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene S = SceneManager.GetSceneAt(i);
                if (!S.isLoaded) continue;
                foreach (GameObject Go in S.GetRootGameObjects())
                {
                    Bounds B;
                    bool Has = TryBounds(Go, out B);
                    R.log.Add("ROOT " + S.name + "/" + Go.name + " active=" + Go.activeSelf + " children=" + Go.transform.childCount + (Has ? " center=" + V(B.center) + " size=" + V(B.size) : " pos=" + V(Go.transform.position)));
                }
            }
        }

        private static void ProbeEnv(Result R)
        {
            R.log.Add("ENV fog=" + RenderSettings.fog + " mode=" + RenderSettings.fogMode + " color=" + RenderSettings.fogColor + " density=" + RenderSettings.fogDensity + " start=" + RenderSettings.fogStartDistance + " end=" + RenderSettings.fogEndDistance + " ambient=" + RenderSettings.ambientLight + " skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));
            foreach (Volume Vo in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Collider Co = Vo.GetComponent<Collider>();
                R.log.Add("VOLUME " + Vo.name + " active=" + Vo.gameObject.activeInHierarchy + " global=" + Vo.isGlobal + " prio=" + Vo.priority + " weight=" + Vo.weight + " profile=" + (Vo.sharedProfile != null ? Vo.sharedProfile.name : "none") + (Co != null ? " center=" + V(Co.bounds.center) + " size=" + V(Co.bounds.size) : " pos=" + V(Vo.transform.position)));
            }
            foreach (Light Li in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (Li.type != LightType.Directional) continue;
                R.log.Add("DIRLIGHT " + Li.name + " intensity=" + Li.intensity + " color=" + Li.color + " euler=" + V(Li.transform.eulerAngles));
            }
            foreach (Camera Ca in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                R.log.Add("CAMERA " + Ca.name + " pos=" + V(Ca.transform.position) + " euler=" + V(Ca.transform.eulerAngles) + " fov=" + Ca.fieldOfView);
            }
        }

        private static void Probe(string Pattern, Result R)
        {
            Regex Rx = new Regex(Pattern);
            int Count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene S = SceneManager.GetSceneAt(i);
                if (!S.isLoaded) continue;
                foreach (GameObject Root in S.GetRootGameObjects())
                {
                    foreach (Transform T in Root.GetComponentsInChildren<Transform>(true))
                    {
                        if (!Rx.IsMatch(T.name)) continue;
                        if (++Count > 150) { R.log.Add("PROBE " + Pattern + " ...생략"); return; }
                        Bounds B;
                        bool Has = TryBounds(T.gameObject, out B);
                        R.log.Add("OBJ " + S.name + ":" + (T.parent != null ? T.parent.name + "/" : "") + T.name + " active=" + T.gameObject.activeInHierarchy + " pos=" + V(T.position) + " fwd=" + V(T.forward) + (Has ? " bcenter=" + V(B.center) + " bsize=" + V(B.size) : ""));
                    }
                }
            }
        }

        private static void RenderShot(Shot E)
        {
            int W = E.width > 0 ? E.width : 1600;
            int H = E.height > 0 ? E.height : 900;
            GameObject Go = new GameObject("__artbible_cam") { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture Rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            Texture2D Tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            try
            {
                Camera Cam = Go.AddComponent<Camera>();
                Vector3 Dir = (E.lookAt - E.pos).normalized;
                Vector3 Up = Mathf.Abs(Vector3.Dot(Dir, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
                Cam.transform.position = E.pos;
                Cam.transform.rotation = Quaternion.LookRotation(Dir, Up);
                Cam.fieldOfView = E.fov > 0f ? E.fov : 55f;
                Cam.orthographic = E.ortho;
                if (E.ortho) Cam.orthographicSize = E.orthoSize;
                Cam.nearClipPlane = 0.1f;
                Cam.farClipPlane = E.far > 0f ? E.far : 600f;
                Cam.clearFlags = CameraClearFlags.Skybox;
                Cam.allowHDR = true;
                UniversalAdditionalCameraData Data = Cam.GetUniversalAdditionalCameraData();
                Data.renderPostProcessing = !E.noPost;
                Data.volumeLayerMask = ~0;
                Data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                Cam.targetTexture = Rt;
                UniversalRenderPipeline.SingleCameraRequest Req = new UniversalRenderPipeline.SingleCameraRequest { destination = Rt };
                if (RenderPipeline.SupportsRenderRequest(Cam, Req)) RenderPipeline.SubmitRenderRequest(Cam, Req);
                else Cam.Render();
                RenderTexture Prev = RenderTexture.active;
                RenderTexture.active = Rt;
                Tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                Tex.Apply();
                RenderTexture.active = Prev;
                File.WriteAllBytes(Path.Combine(OutDir, E.id + ".jpg"), Tex.EncodeToJPG(90));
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

        private static string PathOf(Transform T, Transform Root)
        {
            string P = T.name;
            while (T.parent != null && T != Root) { T = T.parent; P = T.name + "/" + P; }
            return P;
        }

        private static void RenderAsset(AssetShot E, Result R)
        {
            GameObject Src = AssetDatabase.LoadAssetAtPath<GameObject>(E.path);
            if (Src == null) { R.log.Add("ASSET MISSING " + E.id + ": " + E.path); return; }
            int W = E.width > 0 ? E.width : 900;
            int H = E.height > 0 ? E.height : 1200;
            PreviewRenderUtility P = new PreviewRenderUtility();
            try
            {
                GameObject Go = UnityEngine.Object.Instantiate(Src);
                Go.transform.position = Vector3.zero;
                P.AddSingleGO(Go);
                foreach (LODGroup Lg in Go.GetComponentsInChildren<LODGroup>(true)) Lg.ForceLOD(0);
                foreach (Renderer Rn in Go.GetComponentsInChildren<Renderer>(true))
                {
                    string Pth = PathOf(Rn.transform, Go.transform);
                    if (!string.IsNullOrEmpty(E.hide) && Regex.IsMatch(Pth, E.hide)) Rn.enabled = false;
                    if (!string.IsNullOrEmpty(E.only) && !Regex.IsMatch(Pth, E.only)) Rn.enabled = false;
                    if (E.list)
                    {
                        Mesh Me = Rn is SkinnedMeshRenderer Sk ? Sk.sharedMesh : (Rn.GetComponent<MeshFilter>() != null ? Rn.GetComponent<MeshFilter>().sharedMesh : null);
                        R.log.Add("RN " + E.id + " " + Rn.GetType().Name + " " + Pth + " on=" + (Rn.enabled && Rn.gameObject.activeInHierarchy) + " mesh=" + (Me != null ? Me.name + " " + V(Me.bounds.center) + V(Me.bounds.size) : "none") + " b=" + V(Rn.bounds.center) + V(Rn.bounds.size));
                    }
                }
                Bounds B;
                if (!TryBounds(Go, out B)) { R.log.Add("ASSET EMPTY " + E.id); return; }
                if (E.boxSize.y > 0f) B = new Bounds(E.boxCenter, E.boxSize);
                float Fov = E.fov > 0f ? E.fov : 22f;
                float Aspect = (float)W / H;
                float Tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
                float HalfW = Mathf.Max(B.extents.x, B.extents.z);
                float Margin = E.margin > 0f ? E.margin : 1.08f;
                float Dist = Mathf.Max(B.extents.y / Tan, HalfW / (Tan * Aspect)) * Margin + HalfW;
                Quaternion Rot = Quaternion.Euler(E.pitch, E.yaw + 180f, 0f);
                Camera C = P.camera;
                C.fieldOfView = Fov;
                C.clearFlags = CameraClearFlags.SolidColor;
                C.backgroundColor = E.bg.a > 0f ? E.bg : new Color(0.17f, 0.17f, 0.18f, 1f);
                C.transform.rotation = Rot;
                C.transform.position = B.center - Rot * Vector3.forward * Dist;
                C.nearClipPlane = Mathf.Max(0.01f, Dist - B.extents.magnitude * 1.6f);
                C.farClipPlane = Dist + B.extents.magnitude * 1.6f;
                P.lights[0].intensity = E.light > 0f ? E.light : 1.3f;
                P.lights[0].transform.rotation = Rot * Quaternion.Euler(30f, 30f, 0f);
                P.lights[1].intensity = 0.6f;
                P.lights[1].transform.rotation = Rot * Quaternion.Euler(-10f, -140f, 0f);
                P.ambientColor = new Color(0.45f, 0.45f, 0.45f, 1f);
                P.BeginStaticPreview(new Rect(0, 0, W, H));
                P.Render(true);
                Texture2D T = P.EndStaticPreview();
                File.WriteAllBytes(Path.Combine(OutDir, E.id + ".png"), T.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(T);
                R.log.Add("ASSET " + E.id + " size=" + V(B.size));
            }
            finally
            {
                P.Cleanup();
            }
        }
    }
}
