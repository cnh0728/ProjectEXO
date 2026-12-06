using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01PhaseCollapseTests
    {
        private const string MiniBoss01DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string Cut1Path = "Assets/Data/Combat/DA_BossPhaseCut_MB1.asset";
        private const string Cut2Path = "Assets/Data/Combat/DA_BossPhaseCut_MB2.asset";
        private const string SetPiecePath = "Assets/Data/Combat/DA_BossPhaseSetPiece_MB1.asset";
        private const string SetPiecePrefabPath = "Assets/VFX/Enemy/PF_FX_MB1_PhaseCollapse.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";

        // 연출 예산 (41_Phase2_Collapse.md "성능")
        private const int MaxMeshParticles = 130;
        private const int MaxDustParticles = 50;
        private const int MaxDebrisTriangles = 60;

        [Test]
        public void ApplyShake_ZeroStrength_PoseUnchanged_OtherwiseWithinAmplitude()
        {
            FBossPhaseCutConfig Cfg = new FBossPhaseCutConfig { ShakePositionMeters = 0.1f, ShakeRotationDegrees = 1f };
            FCameraPose Pose = new FCameraPose { Position = new Vector3(1f, 2f, 3f), Rotation = Quaternion.Euler(10f, 20f, 0f), FieldOfView = 40f };

            FCameraPose Same = BossPhaseCutSustain.ApplyShake(Pose, Cfg, 0f, 3.7f);
            Assert.AreEqual(Pose.Position, Same.Position);
            Assert.AreEqual(Pose.Rotation, Same.Rotation);

            bool bMoved = false;
            for (int I = 0; I < 50; I++)
            {
                FCameraPose Shaken = BossPhaseCutSustain.ApplyShake(Pose, Cfg, 2f, I * 0.37f);
                float Offset = Vector3.Distance(Pose.Position, Shaken.Position);
                Assert.LessOrEqual(Offset, 0.1f * 2f * Mathf.Sqrt(2f) + 0.0001f);
                Assert.LessOrEqual(Quaternion.Angle(Pose.Rotation, Shaken.Rotation), 1f * 2f * Mathf.Sqrt(3f) + 0.01f);
                Assert.AreEqual(Pose.FieldOfView, Shaken.FieldOfView);
                if (Offset > 0.001f) bMoved = true;
            }

            Assert.IsTrue(bMoved);
        }

        [Test]
        public void MiniBoss02Cut_NewFields_KeepOldBehaviour()
        {
            foreach (FBossPhaseCutShot Shot in AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(Cut2Path).Config.Shots)
            {
                Assert.AreEqual(0f, Shot.ShakeStrength);
                Assert.AreEqual(0f, Shot.ShakeEndStrength);
                Assert.AreEqual(EBossCutArena.Current, Shot.PointArena);
                Assert.IsFalse(Shot.bHidePlayers);
            }
        }

        [Test]
        public void MiniBoss01Cut_CloseBossShots_HidePlayers()
        {
            FBossPhaseCutShot[] Shots = AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(Cut1Path).Config.Shots;
            Assert.IsTrue(Shots[0].bHidePlayers, Shots[0].Note);
            Assert.IsTrue(Shots[1].bHidePlayers, Shots[1].Note);
            foreach (FBossPhaseCutShot Shot in Shots)
            {
                if (!Shot.bHidePlayers) continue;
                Assert.AreEqual(EBossCutFocus.Boss, Shot.Focus, $"'{Shot.Note}': 플레이어를 찍는 샷에서 숨기면 안 된다");
                Assert.IsFalse(Shot.bReturnToPlayer, Shot.Note);
            }
        }

        [Test]
        public void PhaseCutArenas_BeforeHostRelocates_MatchClient()
        {
            GameObject Go = new GameObject("TestBoss");
            BossArena Pavilion = new GameObject("Pavilion").AddComponent<BossArena>();
            BossArena Pond = new GameObject("Pond").AddComponent<BossArena>();
            try
            {
                EnemyBrain Brain = Go.AddComponent<EnemyBrain>();
                SerializedObject So = new SerializedObject(Brain);
                So.FindProperty("Arena").objectReferenceValue = Pavilion;
                SerializedProperty Phases = So.FindProperty("PhaseArenas");
                Phases.arraySize = 1;
                Phases.GetArrayElementAtIndex(0).objectReferenceValue = Pond;
                So.ApplyModifiedPropertiesWithoutUndo();

                // 호스트: 전환 시작 — 현재 구역은 아직 정자
                Brain.SetArenaStage(0);
                Brain.SetPhaseCutStage(1);
                Assert.AreSame(Pavilion, Brain.BossArena);
                Assert.AreSame(Pond, Brain.PhaseCutEnteringArena);
                Assert.AreSame(Pavilion, Brain.PhaseCutLeavingArena);

                // 클라이언트: 전환 시작 때 현재 구역도 올린다 — 컷 구역은 같다
                Brain.SetArenaStage(1);
                Assert.AreSame(Pond, Brain.PhaseCutEnteringArena);
                Assert.AreSame(Pavilion, Brain.PhaseCutLeavingArena);

                Brain.SetPhaseCutStage(0);
                Assert.AreSame(Pavilion, Brain.PhaseCutEnteringArena, "전환 전은 처음 구역");
                Assert.AreSame(Pavilion, Brain.PhaseCutLeavingArena);
            }
            finally
            {
                Object.DestroyImmediate(Go);
                Object.DestroyImmediate(Pavilion.gameObject);
                Object.DestroyImmediate(Pond.gameObject);
            }
        }

        [Test]
        public void ScreenWash_FadesInHoldsAndOut()
        {
            FBossSetPieceScreenWash Wash = new FBossSetPieceScreenWash { StartSeconds = 5f, InSeconds = 0.6f, HoldSeconds = 0.2f, OutSeconds = 0.5f, Color = Color.white };
            Assert.AreEqual(0f, Wash.GetAlpha(4.9f));
            Assert.AreEqual(0.5f, Wash.GetAlpha(5.3f), 0.0001f);
            Assert.AreEqual(1f, Wash.GetAlpha(5.7f));
            Assert.AreEqual(0f, Wash.GetAlpha(6.31f));
            Assert.AreEqual(6.3f, Wash.EndSeconds, 0.0001f);
            Assert.AreEqual(0f, new FBossSetPieceScreenWash().GetAlpha(1f), "기본값은 쓰지 않음");
        }

        [Test]
        public void MiniBoss01SetPiece_TimelineFitsTransition_AndWashCoversRelocate()
        {
            FBossPhaseConfig P = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath).Config.Boss.Phases[0];
            FBossSetPieceConfig Cfg = AssetDatabase.LoadAssetAtPath<BossPhaseSetPieceData>(SetPiecePath).Config;
            Assert.IsTrue(BossPhaseStageRules.Validate(P, out string Error), Error);
            Assert.AreEqual(P.TransitionDuration, AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(Cut1Path).Config.TotalSeconds, 0.0001f);

            float Previous = -1f;
            foreach (FBossSetPieceEvent Event in Cfg.Events)
            {
                Assert.IsNotNull(Event);
                Assert.GreaterOrEqual(Event.StartSeconds, Previous, $"'{Event.Note}': 시각 순서");
                Previous = Event.StartSeconds;
                Assert.Greater(Event.StartSeconds, P.RetryTransitionDuration, $"'{Event.Note}': 재도전(짧은 전환)에서는 나오지 않아야 한다");
                Assert.Less(Event.StartSeconds, P.RelocateSeconds, $"'{Event.Note}': 붕괴는 전장 이동 전에");
                Assert.IsTrue(Event.Prefab != null || Event.Clip != null, $"'{Event.Note}': 빈 줄");
                if (Event.Anchor != EBossSetPieceAnchor.Boss) Assert.AreEqual(EBossSetPieceAnchor.LeavingArena, Event.Anchor, "정자에 덧씌운다");
            }

            Assert.GreaterOrEqual(Cfg.Wash.GetAlpha(P.RelocateSeconds), 0.99f, "전장 이동 순간은 화면이 덮여 있어야 한다");
            Assert.Less(Cfg.Wash.EndSeconds, P.TransitionDuration);
            Assert.LessOrEqual(Cfg.MaxVoices, 4);
        }

        [Test]
        public void MiniBoss01SetPiece_IsWiredAsPhaseChangeSustain()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetPiecePrefabPath);
            Assert.IsNotNull(Prefab);
            BossPhaseSetPieceSustain Sustain = Prefab.GetComponent<BossPhaseSetPieceSustain>();
            Assert.IsNotNull(Sustain);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<BossPhaseSetPieceData>(SetPiecePath), Sustain.SetPieceData);
            SerializedProperty Wash = new SerializedObject(Sustain).FindProperty("WashQuad");
            MeshRenderer Quad = Wash.objectReferenceValue as MeshRenderer;
            Assert.IsNotNull(Quad, "화이트아웃 판");
            Assert.IsFalse(Quad.enabled, "평소에는 그리지 않는다");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Quad.shadowCastingMode);

            bool bFound = false;
            foreach (FEnemySustainCue Row in AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath).Sustains)
            {
                if (Row.Sustain != EEnemySustain.PhaseChange || Row.Prefab != Prefab) continue;
                bFound = true;
                Assert.IsTrue(Row.Anchor.bFollow, "적 아래에 붙어야 보스를 찾는다");
                Assert.IsFalse(Row.Anchor.bUseBone);
            }

            Assert.IsTrue(bFound, "미니보스 1 연출 데이터에 붕괴 연출 줄이 없습니다.");
        }

        [Test]
        public void MiniBoss01SetPiece_EffectsStayInBudget()
        {
            FBossSetPieceConfig Cfg = AssetDatabase.LoadAssetAtPath<BossPhaseSetPieceData>(SetPiecePath).Config;
            int MeshParticles = 0;
            int DustParticles = 0;
            int Systems = 0;
            foreach (FBossSetPieceEvent Event in Cfg.Events)
            {
                if (Event.Prefab == null) continue;
                Assert.AreEqual(0, Event.Prefab.GetComponentsInChildren<Collider>(true).Length, $"{Event.Prefab.name}: 연출 프리팹에 충돌체 금지");
                foreach (ParticleSystem Ps in Event.Prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Systems++;
                    ParticleSystemRenderer Renderer = Ps.GetComponent<ParticleSystemRenderer>();
                    string Where = $"{Event.Prefab.name}/{Ps.name}";
                    Assert.IsFalse(Ps.main.loop, Where);
                    // 두 피어 화면과 매 재생의 잔해 모양을 같게 한다
                    Assert.IsFalse(Ps.useAutoRandomSeed, $"{Where}: 자동 랜덤 시드 금지");
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Renderer.shadowCastingMode, Where);
                    if (Ps.collision.enabled) Assert.AreEqual(ParticleSystemCollisionType.Planes, Ps.collision.type, $"{Where}: 월드 충돌(레이캐스트) 금지");
                    if (Renderer.renderMode == ParticleSystemRenderMode.Mesh)
                    {
                        MeshParticles += Ps.main.maxParticles;
                        Assert.IsTrue(Renderer.enableGPUInstancing, Where);
                        Assert.IsNotNull(Renderer.mesh, Where);
                        Assert.LessOrEqual(Renderer.mesh.triangles.Length / 3, MaxDebrisTriangles, Where);
                        Assert.IsTrue(Renderer.sharedMaterial != null && Renderer.sharedMaterial.enableInstancing, Where);
                    }
                    else if (Renderer.renderMode == ParticleSystemRenderMode.Billboard)
                    {
                        DustParticles += Ps.main.maxParticles;
                    }
                }
            }

            TestContext.WriteLine($"조각 상한 {MeshParticles}, 먼지 상한 {DustParticles}, 파티클 시스템 {Systems}");
            Assert.LessOrEqual(MeshParticles, MaxMeshParticles);
            Assert.LessOrEqual(DustParticles, MaxDustParticles);
        }
    }
}
