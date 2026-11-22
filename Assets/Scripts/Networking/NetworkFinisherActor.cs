using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed class NetworkFinisherActor : IKillFinisherActor
    {
        private readonly NetworkPlayer Player;
        private readonly PlayerMotor Motor;
        private readonly NetworkTransform SyncedTransform;
        private readonly PlayerAnimatorDriver AnimatorDriver;

        public NetworkFinisherActor(NetworkPlayer InPlayer)
        {
            Player = InPlayer;
            Motor = InPlayer.GetComponent<PlayerMotor>();
            SyncedTransform = InPlayer.GetComponent<NetworkTransform>();
            AnimatorDriver = InPlayer.GetComponentInChildren<PlayerAnimatorDriver>(true);
        }

        public static NetworkFinisherActor TryCreate(NetworkPlayer InPlayer)
        {
            return InPlayer != null && InPlayer.IsSpawned && !InPlayer.bIsDead ? new NetworkFinisherActor(InPlayer) : null;
        }

        public Transform Root => Player != null ? Player.transform : null;

        public Animator BodyAnimator => AnimatorDriver != null ? AnimatorDriver.Animator : null;

        public FFinisherAnimation Finisher
        {
            get
            {
                WeaponDefinition Weapon = Player != null ? Player.CurrentWeaponDefinition : null;
                PlayerAnimationSetData Set = Weapon != null ? Weapon.AnimationSet : null;
                return Set != null ? Set.Finisher : null;
            }
        }

        public bool bIsLocallyControlled => Player != null && Player.IsOwner;

        public void PlaceForFinisher(Vector3 Position, Quaternion Rotation)
        {
            if (Player == null || !Player.IsOwner)
            {
                return;
            }

            if (Motor != null) Motor.Teleport(Position);
            else Player.transform.position = Position;
            Player.transform.rotation = Rotation;
            if (SyncedTransform != null)
            {
                SyncedTransform.Teleport(Position, Rotation, Player.transform.localScale);
            }
        }
    }
}
