using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public interface IKillFinisherActor
    {
        Transform Root { get; }
        Animator BodyAnimator { get; }
        FFinisherAnimation Finisher { get; }
        bool bIsLocallyControlled { get; }
        void PlaceForFinisher(Vector3 Position, Quaternion Rotation);
    }

    public interface IKillFinisherPresenter
    {
        bool TryPlayFinisher(IKillFinisherActor Killer);
    }
}
