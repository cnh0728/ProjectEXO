using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 화로·등롱의 3D 소리. 내 캐릭터가 같은 구역에 있을 때만 ZoneAudioPlayer가 켠다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class ZoneAudioEmitter : MonoBehaviour
    {
        public static readonly List<ZoneAudioEmitter> All = new List<ZoneAudioEmitter>(32);

        private AudioSource Source;
        private ZoneAudioArea Area;
        private float FullVolume;
        private float Gain;

        private void Awake()
        {
            Source = GetComponent<AudioSource>();
            FullVolume = Source.volume;
            Source.volume = 0f;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            Gain = 0f;
            Source.Stop();
        }

        public void Tick(ZoneAudioArea Current, float FadeSeconds, float DeltaTime)
        {
            if (Area == null) Area = ZoneAudioArea.Resolve(null, transform.position);
            float Target = Current != null && Area == Current ? 1f : 0f;
            if (Gain == Target) return;

            Gain = ZoneAudioRules.StepVolume(Gain, Target, ZoneAudioRules.FadeSpeed(Gain, 1f - Target, Target, FadeSeconds), DeltaTime);
            Source.volume = FullVolume * Gain;
            if (Gain <= 0f)
            {
                Source.Stop();
            }
            else if (!Source.isPlaying && Source.clip != null)
            {
                // 여러 화로가 같은 박자로 타지 않게 시작 위치를 흩는다
                Source.time = Random.Range(0f, Source.clip.length * 0.99f);
                Source.Play();
            }
        }
    }
}
