using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 컷씬 클립이 몸을 루트에서 멀리 옮기면 발밑에 고정된 경계 상자로는 메시별로 따로 컬링돼 옷만 사라진다
    [DisallowMultipleComponent]
    public sealed class BossIntroBoundsKeeper : MonoBehaviour
    {
        [SerializeField] private BossIntroPlayer Intro;
        [Tooltip("컷씬 동안 경계 상자를 매 프레임 실제 메시에 맞출 스킨 메시.")]
        [SerializeField] private SkinnedMeshRenderer[] Meshes = new SkinnedMeshRenderer[0];

        private bool bHeld;

        public int MeshCount => Meshes != null ? Meshes.Length : 0;

        public SkinnedMeshRenderer GetMesh(int Index)
        {
            return Meshes[Index];
        }

        private void Reset()
        {
            Intro = GetComponent<BossIntroPlayer>();
        }

        private void OnEnable()
        {
            if (Intro != null)
            {
                Intro.Started += OnIntroStarted;
                Intro.Finished += OnIntroFinished;
            }
        }

        private void OnDisable()
        {
            if (Intro != null)
            {
                Intro.Started -= OnIntroStarted;
                Intro.Finished -= OnIntroFinished;
            }

            Hold(false);
        }

        private void OnIntroStarted()
        {
            Hold(true);
        }

        private void OnIntroFinished(bool bCutShort)
        {
            Hold(false);
        }

        private void Hold(bool bOn)
        {
            if (bHeld == bOn)
            {
                return;
            }

            bHeld = bOn;
            for (int I = 0; I < Meshes.Length; I++)
            {
                if (Meshes[I] != null) Meshes[I].updateWhenOffscreen = bOn;
            }
        }
    }
}
