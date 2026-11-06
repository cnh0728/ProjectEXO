using NUnit.Framework;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-06 추가] DEC-045/046 전·후 비교 (DEC-039): 충전 자세 동기화의 메시지 수·바이트.
    /// 전(DEC-044): bIsCharging·ChargeTime을 NetworkAnimator 파라미터로 매 틱 전송 + 상체 레이어 상태 전환(빈 상태 ↔ Charge) 메시지.
    /// 후(DEC-045): NetworkVariable(FChargePoseSync) 시작·끝 2회 + 상체 레이어 가중치가 섞이는 틱의 AnimationMessage.
    /// 페이로드 바이트는 NGO 직렬화기(BytePacker/FastBufferWriter)로 NetworkAnimator.WriteParameters·AnimationState.NetworkSerialize와 같은 순서로 쓴 실측값이다.
    /// 메시지 머리(RPC·NetworkVariable 헤더)와 UTP/UDP 헤더는 상수 추정치이며 실제 패킷 캡처가 아니다 (2인 접속 측정은 NOT RUN).
    /// </summary>
    [Category("Benchmark")]
    public sealed class ChargeSyncBandwidthBenchmarkTests
    {
        private const int TickRate = 30;          // LV_NetSpike NetworkManager TickRate
        private const int FrameRate = 60;
        private const float FullChargeSeconds = 1f; // DA_Weapon_Bow FullChargeTime
        private const float BlendInSeconds = 0.12f; // DA_AnimSet_Bow Charge 기본값
        private const float BlendOutSeconds = 0.1f;
        // 추정치: NGO RPC 메시지 머리(메시지 종류·크기 + NetworkObjectId + BehaviourId + RpcMethodId) ≈ 10 B, byte[] 길이 4 B
        private const int RpcHeaderEstimate = 10;
        // 추정치: NetworkVariable 델타 머리(메시지 종류·크기 + NetworkObjectId + BehaviourIndex + NetworkPlayer 변수 9개 변경 플래그) ≈ 15 B
        private const int NetworkVariableHeaderEstimate = 15;
        private const int ParameterIndexChargeTime = 12;
        private const int ParameterIndexCharging = 13;

        private struct FResult
        {
            public int Messages;
            public int PayloadBytes;
            public int TotalBytesEstimate;
        }

        private static int PackedSize(uint Value)
        {
            using (FastBufferWriter Writer = new FastBufferWriter(16, Allocator.Temp))
            {
                BytePacker.WriteValuePacked(Writer, Value);
                return Writer.Length;
            }
        }

        private static int PackedSize(int Value)
        {
            using (FastBufferWriter Writer = new FastBufferWriter(16, Allocator.Temp))
            {
                BytePacker.WriteValuePacked(Writer, Value);
                return Writer.Length;
            }
        }

        /// <summary>AnimationMessage 하나(AnimationState 1개)의 페이로드: IsDirtyCount(int) + flags + packed StateHash + packed Layer (+ 전환이면 packed Dest) + NormalizedTime + Weight.</summary>
        private static int AnimationStateMessageBytes(int StateHash, int Layer, bool bTransition, int DestinationHash)
        {
            int Size = sizeof(int) + 1 + PackedSize(StateHash) + PackedSize(Layer) + sizeof(float) * 2;
            if (bTransition) Size += PackedSize(DestinationHash);
            return Size;
        }

        /// <summary>파라미터 메시지 페이로드: byte[] 길이(int) + packed 개수 + 항목마다 packed 인덱스 + 값.</summary>
        private static int ParameterEntryBytes(int Index, bool bFloat)
        {
            return PackedSize((uint)Index) + (bFloat ? sizeof(float) : 1);
        }

        private static FResult SimulateBefore(float HoldSeconds, bool bMovingAnyway)
        {
            FResult R = default;
            int Ticks = Mathf.CeilToInt((HoldSeconds + 0.5f) * TickRate);
            float LastSentChargeTime = 0f;
            bool LastSentCharging = false;
            for (int T = 0; T <= Ticks; T++)
            {
                float Time = (float)T / TickRate;
                bool bCharging = Time < HoldSeconds;
                float ChargeTime = bCharging ? Mathf.Clamp01(Time / FullChargeSeconds) * 0.31f : LastSentChargeTime; // 끝나면 값을 갱신하지 않았다
                int Entries = 0;
                int EntryBytes = 0;
                if (bCharging != LastSentCharging) { Entries++; EntryBytes += ParameterEntryBytes(ParameterIndexCharging, false); LastSentCharging = bCharging; }
                if (!Mathf.Approximately(ChargeTime, LastSentChargeTime)) { Entries++; EntryBytes += ParameterEntryBytes(ParameterIndexChargeTime, true); LastSentChargeTime = ChargeTime; }
                if (Entries == 0) continue;

                if (bMovingAnyway)
                {
                    // 이동 중에는 MoveX/MoveY 메시지가 어차피 나가므로 충전 항목 바이트만 더해진다
                    R.PayloadBytes += EntryBytes;
                    R.TotalBytesEstimate += EntryBytes;
                }
                else
                {
                    int Payload = sizeof(int) + PackedSize((uint)Entries) + EntryBytes;
                    R.Messages++;
                    R.PayloadBytes += Payload;
                    R.TotalBytesEstimate += Payload + RpcHeaderEstimate;
                }
            }

            // 상체 레이어 상태 전환: 빈 상태→Charge, Charge→빈 상태 각각 (전환 시작 1 + 도착 1)
            int Charge = Animator.StringToHash("UpperBody.Charge");
            int Empty = Animator.StringToHash("UpperBody.UpperEmpty");
            int StateBytes = AnimationStateMessageBytes(Empty, 1, true, Charge) + AnimationStateMessageBytes(Charge, 1, false, 0)
                             + AnimationStateMessageBytes(Charge, 1, true, Empty) + AnimationStateMessageBytes(Empty, 1, false, 0);
            R.Messages += 4;
            R.PayloadBytes += StateBytes;
            R.TotalBytesEstimate += StateBytes + RpcHeaderEstimate * 4;
            return R;
        }

        private static FResult SimulateAfter(float HoldSeconds)
        {
            FResult R = default;
            // ① NetworkVariable: 시작·끝 2회 (실제 직렬화 크기)
            int SyncBytes;
            using (FastBufferWriter Writer = new FastBufferWriter(64, Allocator.Temp))
            {
                FChargePoseSync Sync = new FChargePoseSync { bCharging = true, FullChargeSeconds = FullChargeSeconds, StartRatio = 0f, Sequence = 1 };
                Writer.WriteNetworkSerializable(in Sync);
                SyncBytes = Writer.Length;
            }

            R.Messages += 2;
            R.PayloadBytes += SyncBytes * 2;
            R.TotalBytesEstimate += (SyncBytes + NetworkVariableHeaderEstimate) * 2;

            // ② 레이어 가중치: PlayerAnimatorDriver와 같은 MoveTowards로 프레임마다 진행, 틱마다 바뀌었으면 1메시지
            int Frames = Mathf.CeilToInt((HoldSeconds + 0.5f) * FrameRate);
            float Weight = 0f;
            float LastSent = 0f;
            int WeightMessageBytes = AnimationStateMessageBytes(0, 1, false, 0);
            int FramesPerTick = FrameRate / TickRate;
            for (int F = 0; F <= Frames; F++)
            {
                float Time = (float)F / FrameRate;
                float Target = Time < HoldSeconds ? 1f : 0f;
                float Blend = Target > Weight ? BlendInSeconds : BlendOutSeconds;
                Weight = Mathf.MoveTowards(Weight, Target, (1f / FrameRate) / Blend);
                if (F % FramesPerTick == 0 && !Mathf.Approximately(Weight, LastSent))
                {
                    LastSent = Weight;
                    R.Messages++;
                    R.PayloadBytes += WeightMessageBytes;
                    R.TotalBytesEstimate += WeightMessageBytes + RpcHeaderEstimate;
                }
            }

            return R;
        }

        [TestCase(1f)]
        [TestCase(2f)]
        [TestCase(4f)]
        public void ChargeSync_BeforeVsAfter_PerCharge(float HoldSeconds)
        {
            FResult BeforeStill = SimulateBefore(HoldSeconds, false);
            FResult BeforeMoving = SimulateBefore(HoldSeconds, true);
            FResult After = SimulateAfter(HoldSeconds);
            Debug.Log($"[ChargeSyncBench] 충전 유지 {HoldSeconds:0.#}s, 틱 {TickRate}Hz, 완충 {FullChargeSeconds}s | " +
                      $"전(정지): 메시지 {BeforeStill.Messages}, 페이로드 {BeforeStill.PayloadBytes} B, 머리 포함 추정 {BeforeStill.TotalBytesEstimate} B | " +
                      $"전(이동 중, 충전 항목만): 페이로드 +{BeforeMoving.PayloadBytes} B + 상태 메시지 4 | " +
                      $"후: 메시지 {After.Messages}, 페이로드 {After.PayloadBytes} B, 머리 포함 추정 {After.TotalBytesEstimate} B");
            Assert.Less(After.Messages, BeforeStill.Messages);
            Assert.Less(After.TotalBytesEstimate, BeforeStill.TotalBytesEstimate);
        }
    }
}
