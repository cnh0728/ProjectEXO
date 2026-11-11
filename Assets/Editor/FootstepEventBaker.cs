using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-10 추가] 발소리 애니메이션 이벤트 자동 베이크. 클립을 휴머노이드 모델에 샘플링해 양발 높이 곡선에서 착지 프레임을 찾고,
    /// FBX 임포터 클립 설정에 Footstep(int 0=왼발, 1=오른발) 이벤트를 쓴다. 기존 다른 이벤트는 보존하고 Footstep만 다시 쓴다.
    /// 쓰는 법: Project 창에서 대상 애니메이션 FBX들과 기준 캐릭터(Animator·휴머노이드 아바타가 있는 프리팹/모델)를 함께 선택 → 메뉴 실행.
    /// 임계값은 DA_FootWater(FootWaterData)의 Bake* 값. 클립을 교체(/hero-asset-swap 등)하면 다시 실행한다.
    /// </summary>
    public static class FootstepEventBaker
    {
        public const string EventName = "Footstep";

        [MenuItem("Tools/EXO/Bake Footstep Events (Selected Clips)")]
        private static void BakeSelected()
        {
            GameObject Reference = null;
            List<string> Paths = new List<string>();
            foreach (Object Obj in Selection.objects)
            {
                // 기준 캐릭터 = 메시와 휴머노이드 Animator가 있는 선택 항목 (애니메이션 전용 FBX는 메시가 없다)
                if (Reference == null && Obj is GameObject Go && HasMesh(Go) && Go.GetComponentInChildren<Animator>(true) is Animator A && A.avatar != null && A.avatar.isHuman)
                {
                    Reference = Go;
                    continue;
                }

                string P = AssetDatabase.GetAssetPath(Obj);
                if (AssetImporter.GetAtPath(P) is ModelImporter && !Paths.Contains(P)) Paths.Add(P);
            }

            if (Reference == null || Paths.Count == 0)
            {
                EditorUtility.DisplayDialog("Bake Footstep Events", "애니메이션 FBX들과 기준 캐릭터(휴머노이드 Animator가 있는 프리팹)를 함께 선택하세요.", "OK");
                return;
            }

            Debug.Log(Bake(Reference, Paths, FindData()));
        }

        private static bool HasMesh(GameObject Go) => Go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null || Go.GetComponentInChildren<MeshRenderer>(true) != null;

        private static FFootWaterConfig FindData()
        {
            string[] Guids = AssetDatabase.FindAssets("t:FootWaterData");
            FootWaterData Data = Guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<FootWaterData>(AssetDatabase.GUIDToAssetPath(Guids[0])) : null;
            if (Data == null) Debug.LogWarning("[FootstepEventBaker] DA_FootWater를 찾지 못해 기본 임계값을 씁니다.");
            return Data != null ? Data.Settings : new FFootWaterConfig();
        }

        /// <summary>기준 모델로 각 FBX의 클립을 샘플링해 Footstep 이벤트를 쓴다. 결과 표(클립·발·시각)를 문자열로 돌려준다.</summary>
        public static string Bake(GameObject ReferenceModel, IReadOnlyList<string> FbxPaths, FFootWaterConfig Cfg)
        {
            StringBuilder Report = new StringBuilder("[FootstepEventBaker] 결과\n");
            GameObject Instance = Object.Instantiate(ReferenceModel);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Animator Anim = Instance.GetComponentInChildren<Animator>(true);
                Transform[] Feet = { Anim.GetBoneTransform(HumanBodyBones.LeftFoot), Anim.GetBoneTransform(HumanBodyBones.RightFoot) };
                List<float> Heights = new List<float>(256);
                List<float> Times = new List<float>(4);

                foreach (string Path in FbxPaths)
                {
                    ModelImporter Importer = (ModelImporter)AssetImporter.GetAtPath(Path);
                    ModelImporterClipAnimation[] Clips = Importer.clipAnimations.Length > 0 ? Importer.clipAnimations : Importer.defaultClipAnimations;
                    Object[] SubAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(Path);
                    bool bChanged = false;

                    for (int C = 0; C < Clips.Length; C++)
                    {
                        AnimationClip Clip = FindClip(SubAssets, Clips[C].name);
                        if (Clip == null)
                        {
                            Report.AppendLine($"  {Clips[C].name}: 클립을 찾지 못함 (건너뜀)");
                            continue;
                        }

                        List<AnimationEvent> Events = new List<AnimationEvent>();
                        foreach (AnimationEvent E in Clips[C].events) if (E.functionName != EventName) Events.Add(E);

                        int Samples = Mathf.Max(8, Mathf.RoundToInt(Clip.length * Cfg.BakeSampleRate));
                        StringBuilder Line = new StringBuilder($"  {Clip.name} ({Clip.length:F2}s):");
                        for (int Foot = 0; Foot < 2; Foot++)
                        {
                            Heights.Clear();
                            for (int S = 0; S < Samples; S++)
                            {
                                Clip.SampleAnimation(Anim.gameObject, Clip.length * S / Samples);
                                Heights.Add(Feet[Foot].position.y);
                            }

                            FootContactMath.FindContactTimes(Heights, Cfg.BakePlantThreshold, Cfg.BakeLiftThreshold, Times);
                            Line.Append(Foot == 0 ? " L[" : " R[");
                            foreach (float T in Times)
                            {
                                Events.Add(new AnimationEvent { functionName = EventName, intParameter = Foot, time = T });
                                Line.Append($"{T:F2} ");
                            }

                            Line.Append(']');
                        }

                        Events.Sort((A, B) => A.time.CompareTo(B.time));
                        Clips[C].events = Events.ToArray();
                        bChanged = true;
                        Report.AppendLine(Line.ToString());
                    }

                    if (bChanged)
                    {
                        Importer.clipAnimations = Clips;
                        Importer.SaveAndReimport();
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }

            return Report.ToString();
        }

        private static AnimationClip FindClip(Object[] SubAssets, string Name)
        {
            foreach (Object O in SubAssets)
            {
                if (O is AnimationClip Clip && Clip.name == Name && !Clip.name.StartsWith("__preview__")) return Clip;
            }

            return null;
        }
    }
}
