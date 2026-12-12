using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FDialogueLine
    {
        [Tooltip("발화자 이름. 명세 5-7: 나레이션(발화자 없는 대사)은 쓰지 않는다.")]
        public string Speaker;
        [Tooltip("대사. 최대 2줄 — 넘으면 줄을 나눠 다음 대사로 쓴다(화면에서 자동으로 나누지 않음).")]
        [TextArea(2, 3)] public string Text;
        [Tooltip("이 대사가 보이는 컷 ID (DA_IntroCuts). 같은 컷의 대사는 붙어 있어야 한다.")]
        public string Cut;
        [Tooltip("이 대사를 듣는 인물들이 고개를 끄덕인다 (인트로 부탁 대사).")]
        public bool bNod;
    }

    // UI 명세서 5-9 DialogueData (순번 = 배열 순서, 발화자, 대사).
    [CreateAssetMenu(fileName = "DA_IntroDialogue", menuName = "ProjectEXO/UI/Intro Dialogue")]
    public sealed class IntroDialogueData : ScriptableObject
    {
        public FDialogueLine[] Lines = Array.Empty<FDialogueLine>();
    }
}
