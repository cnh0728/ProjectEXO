namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 유지 연출 프리팹이 켜지고 꺼지는 순간을 직접 처리하고 싶을 때 구현한다 (서서히 꺼지는 화면 효과 등).
    /// 이 컴포넌트가 프리팹 루트에 있으면 EnemyFeedbackPlayer는 끌 때 오브젝트를 바로 숨기지 않고 EndSustain만 부른다 —
    /// 연출을 마친 뒤 스스로 gameObject.SetActive(false)를 해야 한다. 없으면 켜고 끌 때 SetActive만 한다.
    /// </summary>
    public interface ISustainedCueVisual
    {
        void BeginSustain();
        void EndSustain();
    }
}
