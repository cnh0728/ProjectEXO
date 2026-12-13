using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ProjectEXO.EditorTools
{
    // 아트 씬(LV_ART_Gangnyeongjeon)의 침전을 인트로 세트 프리팹으로 굽는다. 아트 씬은 열어서 옮긴 뒤 저장하지 않고 닫는다 (DEC-049·072).
    public static class IntroStagePrefabBuilder
    {
        private const string MenuPath = "ProjectEXO/Intro/침전 인트로 세트 프리팹 굽기";
        private const string ArtScenePath = "Assets/Scenes/LV_ART_Gangnyeongjeon.unity";
        public const string PrefabPath = "Assets/Prefabs/Intro/PF_Intro_Chimjeon.prefab";
        private const string MoodPath = "Assets/Data/Feedback/DA_StageMood_IntroChimjeon.asset";
        private const string SetRootName = "IntroSet";
        private static readonly Vector3 RoomCenter = new Vector3(-10.6f, 2.73f, -4.87f);
        private static readonly Vector3 KingFace = new Vector3(-11.65f, 3.05f, -4.88f);
        private static readonly string[] FireLights = { "LT_Intro_Candle_L", "LT_Intro_Candle_R", "LT_Intro_Lamp", "LT_Intro_Fill" };

        [MenuItem(MenuPath)]
        public static void Build()
        {
            Scene Existing = SceneManager.GetSceneByPath(ArtScenePath);
            if (Existing.IsValid() && Existing.isLoaded)
            {
                Debug.LogError($"{ArtScenePath}이 열려 있다. 닫고 다시 실행한다 (열린 씬을 옮기면 저장될 수 있다).");
                return;
            }

            Scene Art = EditorSceneManager.OpenScene(ArtScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject Root = new GameObject("PF_Intro_Chimjeon");
                SceneManager.MoveGameObjectToScene(Root, Art);
                foreach (GameObject Go in Art.GetRootGameObjects())
                {
                    if (Go == Root || HasSun(Go)) continue;
                    Go.transform.SetParent(Root.transform, true);
                }

                Transform Set = Root.transform.Find(SetRootName);
                if (Set == null)
                {
                    Debug.LogError($"{ArtScenePath}에 {SetRootName}이 없다. 'ProjectEXO/Intro/강녕전 인트로 세트 배치'를 먼저 돌린다.");
                    return;
                }

                foreach (Camera Cam in Root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(Cam.gameObject);
                foreach (AudioListener Ear in Root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(Ear);

                IntroStage Stage = Root.AddComponent<IntroStage>();
                SerializedObject So = new SerializedObject(Stage);
                AssignBody(So, "Elder", Set.Find("PC_Hyeong"));
                AssignBody(So, "Younger", Set.Find("PC_Au"));
                AssignArray(So.FindProperty("Candles"), FindLights(Set));
                AssignArray(So.FindProperty("Flames"), FindFlames(Set));
                So.FindProperty("Mood").objectReferenceValue = BuildMood(Root, Set);
                So.FindProperty("AmbienceSource").objectReferenceValue = AddSource(Root, "Audio_Ambience");
                So.FindProperty("CandleSource").objectReferenceValue = AddSource(Root, "Audio_Candle");
                So.FindProperty("SfxSource").objectReferenceValue = AddSource(Root, "Audio_Sfx");
                So.ApplyModifiedPropertiesWithoutUndo();
                AddGaze(Root, Set);

                EnsureFolder("Assets/Prefabs/Intro");
                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath, out bool bSaved);
                Debug.Log(bSaved ? $"{PrefabPath} 저장 ({Root.transform.childCount}개 루트)" : $"{PrefabPath} 저장 실패");
            }
            finally
            {
                // Discards every move above: the art scene file is never written.
                EditorSceneManager.CloseScene(Art, true);
            }
        }

        // The level keeps its own sun; the stage is lit by its candles only.
        private static bool HasSun(GameObject Go)
        {
            foreach (Light L in Go.GetComponentsInChildren<Light>(true))
            {
                if (L.type == LightType.Directional) return true;
            }

            return false;
        }

        private static void AssignBody(SerializedObject So, string Prefix, Transform Body)
        {
            if (Body == null)
            {
                Debug.LogError($"{SetRootName}에 {Prefix} 대역이 없다");
                return;
            }

            Animator Anim = Body.GetComponentInChildren<Animator>(true);
            Transform Head = Anim != null && Anim.isHuman ? Anim.GetBoneTransform(HumanBodyBones.Head) : null;
            // The set's stand-ins are generic rigs (no avatar), so fall back to the bone the intro set builder also uses.
            if (Head == null) Head = FindChild(Body, "Head");
            if (Head == null) Debug.LogError($"{Body.name}: 머리 뼈를 못 찾았다. 얼굴 컷이 고정 높이로 잡힌다.");
            So.FindProperty(Prefix + "Body").objectReferenceValue = Body;
            So.FindProperty(Prefix + "Head").objectReferenceValue = Head;
        }

        public static void AddGaze(GameObject Root, Transform Set)
        {
            GameObject Rest = new GameObject("Gaze_KingFace");
            Rest.transform.SetParent(Root.transform, false);
            Rest.transform.localPosition = KingFace;

            SerializedObject So = new SerializedObject(Root.AddComponent<IntroGaze>());
            SerializedProperty Listeners = So.FindProperty("Listeners");
            string[] Names = { "PC_Hyeong", "PC_Au" };
            Listeners.arraySize = Names.Length;
            for (int I = 0; I < Names.Length; I++)
            {
                Transform Body = Set.Find(Names[I]);
                SerializedProperty Listener = Listeners.GetArrayElementAtIndex(I);
                Listener.FindPropertyRelative("Body").objectReferenceValue = Body;
                Listener.FindPropertyRelative("Neck").objectReferenceValue = FindChild(Body, "Neck");
                Listener.FindPropertyRelative("Head").objectReferenceValue = FindChild(Body, "Head");
            }

            So.FindProperty("SpeakerHead").objectReferenceValue = FindChild(Set.Find("NPC_Sanggung"), "Head");
            So.FindProperty("RestTarget").objectReferenceValue = Rest.transform;
            So.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindChild(Transform Parent, string Name)
        {
            foreach (Transform T in Parent.GetComponentsInChildren<Transform>(true))
            {
                if (T.name == Name) return T;
            }

            return null;
        }

        private static List<Object> FindLights(Transform Set)
        {
            List<Object> Result = new List<Object>();
            foreach (string Name in FireLights)
            {
                Transform T = Set.Find(Name);
                if (T != null && T.TryGetComponent(out Light L)) Result.Add(L);
                else Debug.LogError($"{SetRootName}/{Name} 조명이 없다");
            }

            return Result;
        }

        private static List<Object> FindFlames(Transform Set)
        {
            List<Object> Result = new List<Object>();
            foreach (Transform Child in Set)
            {
                if (Child.name.StartsWith("PH_Flame")) Result.Add(Child.gameObject);
            }

            return Result;
        }

        private static StageMoodOverride BuildMood(GameObject Root, Transform Set)
        {
            GameObject Go = new GameObject("Mood");
            Go.transform.SetParent(Root.transform, false);
            Go.transform.position = RoomCenter;
            Volume Post = Set.Find("PP_Intro_Volume") is Transform V ? V.GetComponent<Volume>() : null;
            if (Post != null)
            {
                Post.transform.SetParent(Go.transform, true);
                Post.weight = 0f;
            }

            StageMoodOverride Mood = Go.AddComponent<StageMoodOverride>();
            SerializedObject So = new SerializedObject(Mood);
            So.FindProperty("Data").objectReferenceValue = LoadOrCreateMood();
            So.FindProperty("MoodVolume").objectReferenceValue = Post;
            So.ApplyModifiedPropertiesWithoutUndo();
            Go.SetActive(false);
            return Mood;
        }

        private static StageMoodData LoadOrCreateMood()
        {
            StageMoodData Data = AssetDatabase.LoadAssetAtPath<StageMoodData>(MoodPath);
            if (Data != null) return Data;
            Data = ScriptableObject.CreateInstance<StageMoodData>();
            // Night room lit only by its own candles (인트로 기획안 LGT_Chimjeon_Night); the stage is far from every level light.
            Data.LightRadius = 30f;
            Data.LightIntensityScale = 0f;
            Data.AmbientScale = 0.12f;
            Data.AmbientTint = new Color(1f, 0.8f, 0.62f, 1f);
            Data.bOverrideFog = true;
            Data.FogStartDistance = 60f;
            Data.FogEndDistance = 200f;
            Data.FogColor = new Color(0.05f, 0.04f, 0.035f, 1f);
            Data.FadeStartDistance = 40f;
            Data.FadeFullDistance = 25f;
            Data.FadeInSeconds = 0f;
            Data.FadeOutSeconds = 0f;
            AssetDatabase.CreateAsset(Data, MoodPath);
            return Data;
        }

        private static AudioSource AddSource(GameObject Root, string Name)
        {
            GameObject Go = new GameObject(Name);
            Go.transform.SetParent(Root.transform, false);
            Go.transform.position = RoomCenter;
            AudioSource Source = Go.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.spatialBlend = 0f;
            return Source;
        }

        private static void AssignArray(SerializedProperty Property, List<Object> Values)
        {
            Property.arraySize = Values.Count;
            for (int I = 0; I < Values.Count; I++) Property.GetArrayElementAtIndex(I).objectReferenceValue = Values[I];
        }

        private static void EnsureFolder(string Folder)
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            int Slash = Folder.LastIndexOf('/');
            EnsureFolder(Folder.Substring(0, Slash));
            AssetDatabase.CreateFolder(Folder.Substring(0, Slash), Folder.Substring(Slash + 1));
        }
    }
}
