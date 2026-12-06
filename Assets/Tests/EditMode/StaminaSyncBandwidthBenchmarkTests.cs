using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // DEC-161 동료 기력 동기화 전송량 (DEC-039 전·후). 전: 동기화 없음. 후: 1바이트, 2% 이상 바뀔 때만.
    // 페이로드는 NGO 직렬화기 실측, 메시지 머리는 ChargeSyncBandwidthBenchmarkTests와 같은 추정치. 2인 접속 측정은 NOT RUN.
    [Category("Benchmark")]
    public sealed class StaminaSyncBandwidthBenchmarkTests
    {
        private const int TickRate = 30;
        private const int FrameRate = 60;
        private const float Seconds = 60f;
        private const float ActionEverySeconds = 2.5f;
        private const float ActionCost = 25f;
        private const int NetworkVariableHeaderEstimate = 15;

        private static int ByteVariablePayload()
        {
            using (FastBufferWriter Writer = new FastBufferWriter(8, Allocator.Temp))
            {
                Writer.WriteValueSafe((byte)200);
                return Writer.Length;
            }
        }

        private static int CountTicks(FPlayerCombatConfig Config, float Threshold)
        {
            float Stamina = Config.MaxStamina;
            float LastSpend = -999f;
            float NextAction = 1f;
            byte Variable = 255;
            byte LastTickValue = 255;
            int Messages = 0;
            int FramesPerTick = FrameRate / TickRate;
            int Frames = (int)(Seconds * FrameRate);
            for (int Frame = 0; Frame < Frames; Frame++)
            {
                float Time = Frame / (float)FrameRate;
                if (Time >= NextAction)
                {
                    NextAction += ActionEverySeconds;
                    Stamina = Mathf.Max(0f, Stamina - ActionCost);
                    LastSpend = Time;
                }
                else if (Time - LastSpend >= Config.StaminaRegenDelay)
                {
                    Stamina = Mathf.Min(Config.MaxStamina, Stamina + Config.StaminaRegenPerSecond / FrameRate);
                }

                byte Current = StaminaSyncRules.Quantize(Stamina / Config.MaxStamina);
                if (Threshold <= 0f ? Current != Variable : StaminaSyncRules.ShouldSend(Variable, Current, Threshold)) Variable = Current;
                if (Frame % FramesPerTick == 0 && Variable != LastTickValue)
                {
                    LastTickValue = Variable;
                    Messages++;
                }
            }

            return Messages;
        }

        [Test]
        public void StaminaSync_TwoPercentThreshold_BandwidthPerMinute()
        {
            FPlayerCombatConfig Config = AssetDatabase.LoadAssetAtPath<PlayerCombatData>("Assets/Data/Combat/DA_PlayerCombat.asset").Config;
            int Payload = ByteVariablePayload();
            int EveryChange = CountTicks(Config, 0f);
            int After = CountTicks(Config, 0.02f);
            int AfterBytes = After * (Payload + NetworkVariableHeaderEstimate);
            int EveryBytes = EveryChange * (Payload + NetworkVariableHeaderEstimate);
            Debug.Log($"[StaminaSyncBench] {Seconds:0}s, 틱 {TickRate}Hz, {ActionEverySeconds}s마다 기력 {ActionCost} 소모, 회복 {Config.StaminaRegenPerSecond}/s | " +
                $"전(동기화 없음): 0 msg · 0 B | 매 변화 전송(참고): {EveryChange} msg · {EveryBytes} B | 후(2%): {After} msg · {AfterBytes} B (페이로드 {Payload} B + 머리 추정 {NetworkVariableHeaderEstimate} B) · {AfterBytes / Seconds:0.0} B/s");
            Assert.AreEqual(1, Payload);
            Assert.Less(After, EveryChange);
            Assert.Greater(After, 0);
        }
    }
}
