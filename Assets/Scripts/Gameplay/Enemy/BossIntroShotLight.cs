using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BossIntroShotLight : MonoBehaviour
    {
        [SerializeField] private BossIntroCameraDirector Director;
        [Tooltip("컷마다 옮겨 쓰는 조명 하나. 프리팹의 꺼진 자식 조명을 넣는다.")]
        [SerializeField] private Light KeyLight;

        private int AppliedShot = -1;

        public Light Light => KeyLight;

        private void Reset()
        {
            Director = GetComponent<BossIntroCameraDirector>();
        }

        private void OnDisable()
        {
            Apply(-1);
        }

        private void LateUpdate()
        {
            if (Director == null || KeyLight == null)
            {
                return;
            }

            int Shot = Director.bIsRunning ? Director.ActiveShotIndex : -1;
            if (Shot != AppliedShot || KeyLight.enabled)
            {
                Apply(Shot); // 켜져 있는 동안은 매 프레임 — 보스 부위를 비추는 컷은 보스가 걸어간다
            }
        }

        private void Apply(int Shot)
        {
            AppliedShot = Shot;
            if (KeyLight == null)
            {
                return;
            }

            FBossIntroCameraConfig Cfg = Director != null ? Director.Config : null;
            FBossIntroShot Data = Cfg != null && Shot >= 0 && Shot < Cfg.Shots.Length ? Cfg.Shots[Shot] : null;
            if (Data == null || Data.KeyLight == null || Data.KeyLight.Intensity <= 0f)
            {
                KeyLight.enabled = false;
                return;
            }

            Transform Target = Director.GetShotTarget(Shot);
            bool bSceneAnchor = Data.AnchorIndex >= 0 && Target != Director.transform;
            Quaternion Basis = BossIntroCameraDirector.GetBasis(bSceneAnchor ? Target : Director.transform);
            Vector3 Anchor = bSceneAnchor ? Target.position : BossIntroCameraDirector.GetAnchor(Data, Target, Basis);
            Place(KeyLight, Data.KeyLight, Anchor, Basis);
            KeyLight.enabled = true;
        }

        public static void Place(Light Target, FBossIntroShotLight Data, Vector3 Anchor, Quaternion Basis)
        {
            Vector3 Position = Anchor + Basis * Data.Offset;
            Vector3 Aim = Anchor - Position;
            Target.transform.SetPositionAndRotation(Position, Aim.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Aim) : Quaternion.identity);
            Target.type = LightType.Spot;
            Target.shadows = LightShadows.None;
            Target.color = Data.Color;
            Target.intensity = Data.Intensity;
            Target.range = Data.Range;
            Target.spotAngle = Data.SpotAngle;
        }
    }
}
