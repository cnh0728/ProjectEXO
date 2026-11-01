using System;
using UnityEngine;

namespace ProjectEXO.Save
{
    /// <summary>스냅샷 읽기 실패 이유. 호출자는 로그만 남기고 새로 시작한다.</summary>
    public enum ESnapshotLoadError
    {
        None = 0,
        /// <summary>문자열이 비었다.</summary>
        Empty = 1,
        /// <summary>JSON이 아니다.</summary>
        Malformed = 2,
        /// <summary>Version 필드가 없거나 0 이하.</summary>
        InvalidVersion = 3,
        /// <summary>이 빌드보다 새 버전이 쓴 파일.</summary>
        NewerVersion = 4
    }

    /// <summary>
    /// [2026-11-01 추가] 스냅샷 ↔ JSON (Phase F, DEC-019). 형식은 버전 필드가 있는 JSON(JsonUtility, 설치된 jsonserialize 모듈).
    /// 쓸 때는 항상 <see cref="CurrentVersion"/>을 적고, 읽을 때는 새 버전을 거부하고 구버전은 빠진 필드를 기본값으로 채운다.
    /// 파일 IO는 <see cref="ISnapshotStore"/>가 맡는다. 예외를 밖으로 던지지 않는다.
    /// </summary>
    public static class SnapshotSerializer
    {
        public const int CurrentVersion = 1;

        public static string ToJson(FCheckpointSnapshot Snapshot)
        {
            Snapshot.Version = CurrentVersion;
            Snapshot.Players ??= Array.Empty<FPlayerSnapshot>();
            return JsonUtility.ToJson(Snapshot, true);
        }

        public static bool TryFromJson(string Json, out FCheckpointSnapshot Snapshot, out ESnapshotLoadError Error)
        {
            Snapshot = default;
            Error = ESnapshotLoadError.None;

            if (string.IsNullOrWhiteSpace(Json))
            {
                Error = ESnapshotLoadError.Empty;
                return false;
            }

            try
            {
                Snapshot = JsonUtility.FromJson<FCheckpointSnapshot>(Json);
            }
            catch (ArgumentException)
            {
                Error = ESnapshotLoadError.Malformed;
                return false;
            }

            if (Snapshot.Version <= 0)
            {
                Error = ESnapshotLoadError.InvalidVersion;
                return false;
            }

            if (Snapshot.Version > CurrentVersion)
            {
                Error = ESnapshotLoadError.NewerVersion;
                return false;
            }

            Snapshot = Migrate(Snapshot);
            return true;
        }

        /// <summary>구버전 파일의 빠진 필드를 기본값으로 채운다. 항목이 늘면 여기에 버전별 변환을 추가한다.</summary>
        private static FCheckpointSnapshot Migrate(FCheckpointSnapshot Snapshot)
        {
            Snapshot.Players ??= Array.Empty<FPlayerSnapshot>();
            if (Snapshot.CheckpointIndex < 0)
            {
                Snapshot.CheckpointIndex = 0;
            }

            Snapshot.Version = CurrentVersion;
            return Snapshot;
        }
    }
}
