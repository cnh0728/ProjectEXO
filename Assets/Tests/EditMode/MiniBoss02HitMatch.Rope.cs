using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public struct FMiniBoss02RopeHeight
    {
        public string Name;
        public float AnchorMin, AnchorMax;
        public float LowestAll;
        public float LowestInWindow;
    }

    public static partial class MiniBoss02HitMatch
    {
        private const float RopeSampleStep = 1f / 60f;

        // 상모 끈이 지면을 뚫는지·판정 창 동안 사람 높이까지 내려오는지. 평소 움직임(대기·걷기)은 기본 자세 앵커에서 잰다.
        public static string RopeHeights(List<FMiniBoss02RopeHeight> Results = null, bool bTimeline = false)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyCombatData Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue as EnemyCombatData;
            UnityEngine.SceneManagement.Scene Preview = EditorSceneManager.NewPreviewScene();
            StringBuilder Report = new StringBuilder("motion | anchor y min~max | lowest rope y (all) | lowest rope y (hit window)\n");
            FRig Rig = null;
            try
            {
                GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Rig = BuildRig(Instance, new FMiniBoss02HitSettings());

                foreach (BoneChainMotionData Motion in new[] { Data.Config.ChainMotionPreFight, Data.Config.ChainMotionDefault })
                {
                    if (Motion == null) continue;
                    FMiniBoss02RopeHeight Row = NewRow(Motion.name);
                    for (float T = 0f; T <= Motion.Duration; T += RopeSampleStep)
                    {
                        PoseRope(Rig, Motion, T);
                        Accumulate(Rig, ref Row, false);
                    }

                    Add(Report, Results, Row);
                }

                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack == null || Attack.ChainMotion == null || Attack.Clip == null)
                    {
                        continue;
                    }

                    float Total = Attack.TotalDuration;
                    float Speed = Mathf.Clamp(Attack.Clip.length / Total, 0.2f, 12f);
                    FMiniBoss02RopeHeight Row = NewRow(Attack.Name);
                    StringBuilder Timeline = new StringBuilder("  t: anchor/lowest");
                    int Step = 0;
                    for (float T = 0f; T <= Total; T += RopeSampleStep, Step++)
                    {
                        Pose(Rig, Attack, T, Speed);
                        Accumulate(Rig, ref Row, InWindow(Attack, T));
                        if (bTimeline && Step % 6 == 0) Timeline.Append(" " + T.ToString("F1") + (InWindow(Attack, T) ? "*" : "") + ":" + Rig.RopeBones[0].position.y.ToString("F1") + "/" + Lowest(Rig).ToString("F1"));
                    }

                    Add(Report, Results, Row);
                    if (bTimeline) Report.AppendLine(Timeline.ToString());
                }

                return Report.ToString();
            }
            finally
            {
                Release(Rig);
                EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        private static FMiniBoss02RopeHeight NewRow(string Name)
        {
            return new FMiniBoss02RopeHeight { Name = Name, AnchorMin = float.MaxValue, AnchorMax = float.MinValue, LowestAll = float.MaxValue, LowestInWindow = float.MaxValue };
        }

        private static bool InWindow(FEnemyAttackDefinition Attack, float T)
        {
            for (int H = 0; H < Attack.Hits; H++)
            {
                float Start = Attack.GetHitStart(H);
                if (T >= Start && T <= Start + Attack.Active) return true;
            }

            return false;
        }

        private static void PoseRope(FRig Rig, BoneChainMotionData Motion, float Time)
        {
            Quaternion Basis = Rig.Root.rotation;
            Vector3 Up = Rig.Root.up;
            float SagFloor = Motion.SagFloor(ProjectEXO.Gameplay.BoneChainMotion.HeightAbove(Rig.RopeBones[0], Rig.Root), ProjectEXO.Gameplay.BoneChainMotion.MeasureLength(Rig.RopeBones));
            for (int I = 0; I < Rig.RopeBones.Length; I++)
            {
                Motion.Evaluate(Time, Mathf.Min(I, Rig.RopeBones.Length - 2), out float X, out float Y, out float Z, SagFloor, Rig.RopeBones.Length - 2);
                Vector3 Direction = Basis * new Vector3(X, Y, Z);
                Rig.RopeBones[I].rotation = Quaternion.LookRotation(Direction, Mathf.Abs(Vector3.Dot(Direction, Up)) > 0.99f ? Rig.Root.forward : Up);
            }
        }

        private static void Accumulate(FRig Rig, ref FMiniBoss02RopeHeight Row, bool bInWindow)
        {
            float Anchor = Rig.RopeBones[0].position.y;
            Row.AnchorMin = Mathf.Min(Row.AnchorMin, Anchor);
            Row.AnchorMax = Mathf.Max(Row.AnchorMax, Anchor);
            for (int I = 0; I < Rig.RopeBones.Length; I++)
            {
                float Y = Rig.RopeBones[I].position.y;
                Row.LowestAll = Mathf.Min(Row.LowestAll, Y);
                if (bInWindow) Row.LowestInWindow = Mathf.Min(Row.LowestInWindow, Y);
            }
        }

        private static float Lowest(FRig Rig)
        {
            float Result = float.MaxValue;
            for (int I = 0; I < Rig.RopeBones.Length; I++) Result = Mathf.Min(Result, Rig.RopeBones[I].position.y);
            return Result;
        }

        private static void Add(StringBuilder Report, List<FMiniBoss02RopeHeight> Results, FMiniBoss02RopeHeight Row)
        {
            Results?.Add(Row);
            Report.AppendLine(Row.Name + " | " + Row.AnchorMin.ToString("F2") + "~" + Row.AnchorMax.ToString("F2") + " | " + Row.LowestAll.ToString("F2") + " | "
                + (Row.LowestInWindow < float.MaxValue ? Row.LowestInWindow.ToString("F2") : "-"));
        }
    }
}
