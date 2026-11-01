namespace ProjectEXO.Save
{
    /// <summary>
    /// [2026-11-01 추가] 스냅샷 문자열의 저장소 (Phase F, DEC-019). 슬롯 번호로 구분한다 (지금은 0 하나).
    /// 구현은 파일(<see cref="FileSnapshotStore"/>). 테스트·플랫폼 교체를 위해 인터페이스로 둔다. 실패는 예외가 아니라 false.
    /// </summary>
    public interface ISnapshotStore
    {
        bool Exists(int Slot);
        bool TryLoad(int Slot, out string Json);
        bool TrySave(int Slot, string Json);
        /// <summary>파일이 있었으면 지우고 true, 없었으면 false.</summary>
        bool Delete(int Slot);
    }
}
