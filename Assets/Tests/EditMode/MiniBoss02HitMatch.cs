using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;

namespace ProjectEXO.Tests.EditMode
{
    // 판정 후보 값. NaN·null이면 프리팹·데이터 값을 그대로 쓴다.
    // 판정 시각 후보는 공격 전체 길이(클립 재생 속도)를 그대로 두고 빈틈(Recovery)으로 맞춘다고 본다
    public sealed class FMiniBoss02HitSettings
    {
        public float BladeRadius = float.NaN;
        public float ForwardAssistLength = float.NaN;
        public float WeaponSweepStep = float.NaN;
        public float RopeSweepStep = float.NaN;
        public int RopeSweepFromSegment = -1;
        public float FootSweepStep = float.NaN;
        public Dictionary<string, float[]> HitStartTimes = new Dictionary<string, float[]>();
        public Dictionary<string, float> Active = new Dictionary<string, float>();
        public float FrameRate = 60f;
        public string OnlyPrefix = "";
    }

    public struct FMiniBoss02HitResult
    {
        public string Name;
        public int Both;
        public int LooksNotHit;
        public int HitNotLooks;
        public int SwingLooks;
        public int SwingLooksNotHit;
        public int MaxQueries;
    }

    // 미니보스 2 공격 판정이 보이는 모습과 얼마나 맞는지 잰다 (DEC-130과 같은 방식: 판정 창 동안 "맞음" vs "닿아 보임").
    // 플레이어 캡슐(반지름 0.4, 키 1.8)을 보스 주변 0.5m 격자(±4m, 보스 몸 안 제외)에 두고, 판정은 게임 프레임 간격으로, 보임은 240Hz로 잰다.
    // shortcut: 보스 루트 이동(곡선 이동·물러나기)은 넣지 않고 보스 기준 좌표로만 잰다, 이동 중 공격에서 차이가 크다는 피드백이 오면 이동 곡선을 더한다.
    public static partial class MiniBoss02HitMatch
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const float PlayerRadius = 0.4f;
        private const float PlayerBottom = 0.4f;
        private const float PlayerTop = 1.4f;
        private const float GridHalf = 4f;
        private const float GridStep = 0.5f;
        private const float VisualRate = 240f;
        private const float SwingRate = 60f;
        private const float SwingSpeedGate = 4f;
        private const float EdgeSampleStep = 0.1f;

        private struct FSegment
        {
            public Vector3 A;
            public Vector3 B;
            public float Radius;
        }

        private sealed class FRig
        {
            public Transform Root;
            public Animator Model;
            public BoneChainBodyFollow Follow;
            public Vector3 ModelLocalPosition;
            public Quaternion ModelLocalRotation;
            public Transform BladeBase, BladeTip, OffBase, OffTip;
            public float BladeRadius, Assist, WeaponSweep;
            public EnemyStrikeChain[] Chains;
            public float[] ChainSweep;
            public int[] ChainSweepFrom;
            public Transform[] RopeBones;
            public SkinnedMeshRenderer[] RopeRenderers;
            public SkinnedMeshRenderer Body;
            public int[] PartsVertices;
            public int[] PartsLongEdges = new int[0];
            public int[][] FootVertices;
            public Mesh Baked;
            public readonly List<Vector3> BakedVertices = new List<Vector3>();
            public UnityEngine.Playables.PlayableGraph Graph;
            public UnityEngine.Animations.AnimationClipPlayable Playable;
            public AnimationClip Clip;
        }

        public static string Measure(FMiniBoss02HitSettings Settings, List<FMiniBoss02HitResult> Results = null)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyCombatData Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue as EnemyCombatData;
            UnityEngine.SceneManagement.Scene Preview = EditorSceneManager.NewPreviewScene();
            StringBuilder Report = new StringBuilder();
            FRig Rig = null;
            try
            {
                GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Rig = BuildRig(Instance, Settings);
                List<Vector2> Cells = BuildCells(Instance.GetComponent<CharacterController>().radius);
                Report.AppendLine("frame " + Settings.FrameRate + "Hz, cells " + Cells.Count + ", blade r " + Rig.BladeRadius + " assist " + Rig.Assist + " sweep " + Rig.WeaponSweep
                    + ", rope sweep " + Rig.ChainSweep[0] + " from " + Rig.ChainSweepFrom[0] + ", foot sweep " + (Rig.ChainSweep.Length > 1 ? Rig.ChainSweep[1] : 0f));
                Report.AppendLine("attack | match% | hit-overlap% | looks-not-hit | hit-not-looks | both | swing-looks | swing-looks-not-hit | queries/tick avg max");
                int TotalMatch = 0, TotalCells = 0, TotalLooksNotHit = 0, TotalHitNotLooks = 0, TotalBoth = 0, TotalSwingNotHit = 0;
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack == null || !Attack.bDealsDamage || Attack.Clip == null || Attack.ProjectilePrefab != null || !Attack.Name.StartsWith(Settings.OnlyPrefix))
                    {
                        continue;
                    }

                    float[] Starts = GetStarts(Attack, Settings);
                    float Active = Settings.Active.ContainsKey(Attack.Name) ? Settings.Active[Attack.Name] : Attack.Active;
                    float Total = Attack.TotalDuration;
                    float Speed = Mathf.Clamp(Attack.Clip.length / Total, 0.2f, 12f);
                    bool[] Hit = new bool[Cells.Count];
                    bool[] Looks = new bool[Cells.Count];
                    bool[] SwingLooks = new bool[Cells.Count];
                    long Queries = 0;
                    int Ticks = 0, MaxQueries = 0;
                    for (int H = 0; H < Starts.Length; H++)
                    {
                        SimulateJudgment(Rig, Attack, Starts[H], Starts[H] + Active, Speed, Settings.FrameRate, Cells, Hit, ref Queries, ref Ticks, ref MaxQueries);
                        SimulateVisual(Rig, Attack, Starts[H], Starts[H] + Active, Speed, Cells, Looks, 0f);
                    }

                    // 판정 창 밖이라도 휘두르는 중(판정 부위가 빠르게 움직임)에 닿아 보이면 플레이어는 맞았다고 느낀다
                    SimulateVisual(Rig, Attack, 0f, Total, Speed, Cells, SwingLooks, SwingSpeedGate);

                    int Match = 0, LooksNotHit = 0, HitNotLooks = 0, Both = 0, Swing = 0, SwingNotHit = 0;
                    for (int C = 0; C < Cells.Count; C++)
                    {
                        if (Hit[C] == Looks[C]) Match++;
                        if (Hit[C] && Looks[C]) Both++;
                        if (Looks[C] && !Hit[C]) LooksNotHit++;
                        if (Hit[C] && !Looks[C]) HitNotLooks++;
                        if (SwingLooks[C]) Swing++;
                        if (SwingLooks[C] && !Hit[C]) SwingNotHit++;
                    }

                    Results?.Add(new FMiniBoss02HitResult { Name = Attack.Name, Both = Both, LooksNotHit = LooksNotHit, HitNotLooks = HitNotLooks, SwingLooks = Swing, SwingLooksNotHit = SwingNotHit, MaxQueries = MaxQueries });
                    TotalMatch += Match; TotalCells += Cells.Count; TotalLooksNotHit += LooksNotHit; TotalHitNotLooks += HitNotLooks; TotalBoth += Both; TotalSwingNotHit += SwingNotHit;
                    Report.AppendLine(Attack.Name + " | " + (100f * Match / Cells.Count).ToString("F0") + " | " + Overlap(Both, LooksNotHit, HitNotLooks) + " | " + LooksNotHit + " | " + HitNotLooks + " | " + Both + " | " + Swing + " | " + SwingNotHit + " | "
                        + (Ticks > 0 ? ((float)Queries / Ticks).ToString("F1") : "0") + " " + MaxQueries);
                }

                Report.AppendLine("TOTAL | " + (100f * TotalMatch / Mathf.Max(1, TotalCells)).ToString("F0") + " | " + Overlap(TotalBoth, TotalLooksNotHit, TotalHitNotLooks) + " | " + TotalLooksNotHit + " | " + TotalHitNotLooks + " | " + TotalBoth + " | - | " + TotalSwingNotHit);
                return Report.ToString();
            }
            finally
            {
                Release(Rig);
                EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        // 판정이 붙은 부위 끝의 빠르기 꼭짓점(휘두름)과 판정 창 가운데의 차이. 클립 시각과 공격 시각을 함께 적는다.
        public static string Swings(FMiniBoss02HitSettings Settings)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyCombatData Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue as EnemyCombatData;
            UnityEngine.SceneManagement.Scene Preview = EditorSceneManager.NewPreviewScene();
            StringBuilder Report = new StringBuilder();
            FRig Rig = null;
            try
            {
                GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Rig = BuildRig(Instance, Settings);
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack == null || !Attack.bDealsDamage || Attack.Clip == null || Attack.bUsesChain)
                    {
                        continue;
                    }

                    float[] Starts = GetStarts(Attack, Settings);
                    float Active = Settings.Active.ContainsKey(Attack.Name) ? Settings.Active[Attack.Name] : Attack.Active;
                    float Total = Attack.TotalDuration;
                    float Speed = Mathf.Clamp(Attack.Clip.length / Total, 0.2f, 12f);
                    List<float> Peaks = FindSwings(Rig, Attack.Clip, out float MaxSpeed);
                    StringBuilder Line = new StringBuilder(Attack.Name + " total " + Total.ToString("F2") + " speed " + Speed.ToString("F2") + " peak " + MaxSpeed.ToString("F1") + "m/s swings(attack s):");
                    foreach (float Peak in Peaks) Line.Append(" " + (Peak / Speed).ToString("F2"));
                    Line.Append(" | windows:");
                    for (int H = 0; H < Starts.Length; H++)
                    {
                        float Center = Starts[H] + Active * 0.5f;
                        float Nearest = float.MaxValue;
                        foreach (float Peak in Peaks) Nearest = Mathf.Min(Nearest, Mathf.Abs(Peak / Speed - Center));
                        Line.Append(" [" + Starts[H].ToString("F2") + "~" + (Starts[H] + Active).ToString("F2") + " gap " + Nearest.ToString("F2") + "]");
                    }

                    Report.AppendLine(Line.ToString());
                }

                return Report.ToString();
            }
            finally
            {
                Release(Rig);
                EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        private static string Overlap(int Both, int LooksNotHit, int HitNotLooks)
        {
            int Union = Both + LooksNotHit + HitNotLooks;
            return Union > 0 ? (100f * Both / Union).ToString("F0") : "-";
        }

        private static float[] GetStarts(FEnemyAttackDefinition Attack, FMiniBoss02HitSettings Settings)
        {
            if (Settings.HitStartTimes.ContainsKey(Attack.Name))
            {
                return Settings.HitStartTimes[Attack.Name];
            }

            float[] Starts = new float[Attack.Hits];
            for (int H = 0; H < Starts.Length; H++) Starts[H] = Attack.GetHitStart(H);
            return Starts;
        }
    }
}
