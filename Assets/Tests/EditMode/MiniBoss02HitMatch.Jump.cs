using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 상모 공격을 점프로 피할 수 있는지 잰다: 피격 캡슐을 점프 높이만큼 올려 판정을 다시 돌린다.
    // shortcut: 점프 중 수평 이동·보스 루트 이동은 넣지 않는다(제자리 점프, 보스 기준 좌표), 이동 회피가 궁금해지면 궤적을 더한다.
    public static partial class MiniBoss02HitMatch
    {
        private const float JumpGridHalf = 5f;
        private const float LiftStep = 0.05f;

        public static string JumpAvoid(float JumpHeight, float Gravity, float FrameRate)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyCombatData Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue as EnemyCombatData;
            UnityEngine.SceneManagement.Scene Preview = EditorSceneManager.NewPreviewScene();
            StringBuilder Report = new StringBuilder();
            FRig Rig = null;
            float V0 = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            float Air = 2f * V0 / -Gravity;
            int Levels = Mathf.CeilToInt(JumpHeight / LiftStep) + 1;
            try
            {
                GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Rig = BuildRig(Instance, new FMiniBoss02HitSettings { FrameRate = FrameRate });
                List<Vector2> Cells = BuildJumpCells(Instance.GetComponent<CharacterController>().radius);
                Report.AppendLine("jump " + JumpHeight + "m, g " + Gravity + ", air " + Air.ToString("F2") + "s, frame " + FrameRate + "Hz, cells " + Cells.Count + " (±" + JumpGridHalf + "m), lift step " + LiftStep);
                Report.AppendLine("attack | band | standing-hit | one-jump-avoid | each-window-avoid | tolerance s (median, max)");
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack == null || !Attack.bDealsDamage || Attack.Clip == null || !Attack.bUsesChain || Attack.ChainMotion == null)
                    {
                        continue;
                    }

                    float Speed = Mathf.Clamp(Attack.Clip.length / Attack.TotalDuration, 0.2f, 12f);
                    // [창][프레임][칸] = 맞는 가장 낮은 높이 단계부터의 비트 (단계 수 ≤ 32)
                    List<float> FrameTimes = new List<float>();
                    List<int> FrameWindow = new List<int>();
                    List<uint[]> HitMasks = new List<uint[]>();
                    for (int H = 0; H < Attack.Hits; H++)
                    {
                        float Start = Attack.GetHitStart(H);
                        CollectLiftMasks(Rig, Attack, Start, Start + Attack.Active, Speed, FrameRate, Cells, Levels, H, FrameTimes, FrameWindow, HitMasks);
                    }

                    float First = FrameTimes[0], Last = FrameTimes[FrameTimes.Count - 1];
                    int[] Bands = { 0, 0, 0 }, BandHit = { 0, 0, 0 }, BandOne = { 0, 0, 0 }, BandEach = { 0, 0, 0 };
                    List<float>[] Tolerance = { new List<float>(), new List<float>(), new List<float>() };
                    for (int C = 0; C < Cells.Count; C++)
                    {
                        int Band = Cells[C].magnitude < 2.5f ? 0 : Cells[C].magnitude < 4f ? 1 : 2;
                        Bands[Band]++;
                        bool bStandingHit = false;
                        for (int F = 0; F < FrameTimes.Count && !bStandingHit; F++) bStandingHit = (HitMasks[F][C] & 1u) != 0;
                        if (!bStandingHit) continue;
                        BandHit[Band]++;

                        int Good = 0;
                        bool[] WindowOk = new bool[Attack.Hits];
                        for (float T0 = First - Air; T0 <= Last + 0.0001f; T0 += 1f / FrameRate)
                        {
                            bool bAll = true;
                            bool[] WindowHit = new bool[Attack.Hits];
                            for (int F = 0; F < FrameTimes.Count; F++)
                            {
                                int Level = LiftLevel(FrameTimes[F] - T0, V0, Gravity, Air);
                                if ((HitMasks[F][C] & (1u << Level)) != 0) { bAll = false; WindowHit[FrameWindow[F]] = true; }
                            }

                            if (bAll) Good++;
                            for (int W = 0; W < Attack.Hits; W++) if (!WindowHit[W] && WindowTouched(HitMasks, FrameWindow, C, W)) WindowOk[W] = true;
                        }

                        bool bEach = true;
                        for (int W = 0; W < Attack.Hits; W++) if (WindowTouched(HitMasks, FrameWindow, C, W) && !WindowOk[W]) bEach = false;
                        if (Good > 0) { BandOne[Band]++; Tolerance[Band].Add(Good / FrameRate); }
                        if (bEach) BandEach[Band]++;
                    }

                    string[] BandNames = { "0-2.5m", "2.5-4m", "4-5m" };
                    for (int B = 0; B < 3; B++)
                    {
                        Tolerance[B].Sort();
                        string Tol = Tolerance[B].Count > 0 ? Tolerance[B][Tolerance[B].Count / 2].ToString("F2") + ", " + Tolerance[B][Tolerance[B].Count - 1].ToString("F2") : "-";
                        Report.AppendLine(Attack.Name + " | " + BandNames[B] + " | " + BandHit[B] + "/" + Bands[B] + " | " + BandOne[B] + " | " + BandEach[B] + " | " + Tol);
                    }
                }

                return Report.ToString();
            }
            finally
            {
                Release(Rig);
                EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        private static List<Vector2> BuildJumpCells(float BossRadius)
        {
            List<Vector2> Cells = new List<Vector2>();
            for (float X = -JumpGridHalf; X <= JumpGridHalf + 0.001f; X += GridStep)
            {
                for (float Z = -JumpGridHalf; Z <= JumpGridHalf + 0.001f; Z += GridStep)
                {
                    float D2 = X * X + Z * Z;
                    if (D2 >= (BossRadius + PlayerRadius) * (BossRadius + PlayerRadius) && D2 <= JumpGridHalf * JumpGridHalf) Cells.Add(new Vector2(X, Z));
                }
            }

            return Cells;
        }

        // 내림: 실제보다 낮게 잡아 피했다고 과하게 세지 않는다
        private static int LiftLevel(float Tau, float V0, float Gravity, float Air)
        {
            if (Tau <= 0f || Tau >= Air) return 0;
            float Lift = V0 * Tau + 0.5f * Gravity * Tau * Tau;
            return Mathf.Max(0, Mathf.FloorToInt(Lift / LiftStep + 0.0001f));
        }

        private static bool WindowTouched(List<uint[]> HitMasks, List<int> FrameWindow, int Cell, int Window)
        {
            for (int F = 0; F < HitMasks.Count; F++) if (FrameWindow[F] == Window && (HitMasks[F][Cell] & 1u) != 0) return true;
            return false;
        }

        private static void CollectLiftMasks(FRig Rig, FEnemyAttackDefinition Attack, float Start, float End, float Speed, float FrameRate, List<Vector2> Cells, int Levels, int Window,
            List<float> FrameTimes, List<int> FrameWindow, List<uint[]> HitMasks)
        {
            List<FSegment> Shapes = new List<FSegment>();
            Vector3[][] Previous = null;
            for (float T = Start; T <= End + 0.0001f; T += 1f / FrameRate)
            {
                Pose(Rig, Attack, T, Speed);
                Shapes.Clear();
                Vector3[][] Now = CollectJudgmentPoints(Rig, Attack);
                for (int G = 0; G < Now.Length; G++)
                {
                    float Sweep = GroupSweep(Rig, Attack, G, out float Radius, out int SweepFrom);
                    Vector3[] Points = Now[G];
                    if (Points.Length == 1)
                    {
                        AddSwept(Shapes, Previous != null ? Previous[G][0] : Points[0], Previous != null ? Previous[G][0] : Points[0], Points[0], Points[0], Radius, Previous != null ? Sweep : 0f);
                        continue;
                    }

                    for (int S = 0; S + 1 < Points.Length; S++)
                    {
                        float SegmentRadius = Rig.Chains[Attack.ChainParts[G].Chain].GetSegmentRadius(S);
                        bool bSweep = Previous != null && S >= SweepFrom;
                        AddSwept(Shapes, Previous != null ? Previous[G][S] : Points[S], Previous != null ? Previous[G][S + 1] : Points[S + 1], Points[S], Points[S + 1], SegmentRadius, bSweep ? Sweep : 0f);
                    }
                }

                Previous = Now;
                uint[] Masks = new uint[Cells.Count];
                for (int C = 0; C < Cells.Count; C++)
                {
                    for (int L = 0; L < Levels; L++)
                    {
                        float Lift = L * LiftStep;
                        Vector3 P0 = new Vector3(Cells[C].x, PlayerBottom + Lift, Cells[C].y);
                        Vector3 P1 = new Vector3(Cells[C].x, PlayerTop + Lift, Cells[C].y);
                        foreach (FSegment Shape in Shapes)
                        {
                            if (SegmentDistance(Shape.A, Shape.B, P0, P1) <= Shape.Radius + PlayerRadius) { Masks[C] |= 1u << L; break; }
                        }
                    }
                }

                FrameTimes.Add(T);
                FrameWindow.Add(Window);
                HitMasks.Add(Masks);
            }
        }
    }
}
