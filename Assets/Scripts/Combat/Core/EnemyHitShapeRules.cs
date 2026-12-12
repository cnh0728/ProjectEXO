using System;

namespace ProjectEXO.Combat.Core
{
    public enum EEnemyHitShape : byte
    {
        // 무기 궤적(WeaponTrace). 기존 적 공격.
        Weapon = 0,
        // 적 중심 원. 반지름을 크게 잡으면 경기장 전체(꽃비).
        Circle = 1,
        // 적 정면 부채꼴 (반지름 + 전체 각도).
        Cone = 2,
        // 적 정면 직사각형 (길이 + 폭).
        Box = 3,
        // 프리팹의 본 체인(상모 끈·발)을 따라 놓은 캡슐. 모양 계산은 EnemyChainStrike가 물리 겹침으로 한다.
        Chain = 4
    }

    // 적 기준 좌표(정면 +Z, 오른쪽 +X, 수평)로 받은 점이 판정 모양 안인지. Margin은 맞는 쪽 몸 반지름만큼 넓혀 준다.
    public static class EnemyHitShapeRules
    {
        public static bool Contains(EEnemyHitShape Shape, float Radius, float AngleDegrees, float Length, float Width, float LocalX, float LocalZ, float Margin, float BackLength = 0f)
        {
            switch (Shape)
            {
                case EEnemyHitShape.Circle:
                    return LocalX * LocalX + LocalZ * LocalZ <= Square(Radius + Margin);
                case EEnemyHitShape.Cone:
                {
                    float DistanceSqr = LocalX * LocalX + LocalZ * LocalZ;
                    if (DistanceSqr > Square(Radius + Margin))
                    {
                        return false;
                    }

                    // 몸 안쪽까지 붙은 상대는 각도와 관계없이 맞는다
                    if (DistanceSqr <= Margin * Margin)
                    {
                        return true;
                    }

                    double Angle = Math.Atan2(Math.Abs(LocalX), LocalZ) * (180.0 / Math.PI);
                    return Angle <= AngleDegrees * 0.5f;
                }
                case EEnemyHitShape.Box:
                    return LocalZ >= -Margin - BackLength && LocalZ <= Length + Margin && Math.Abs(LocalX) <= Width * 0.5f + Margin;
                default:
                    return false;
            }
        }

        // 겹침 검사용 구 반지름: 모양을 모두 덮는 최소 반지름.
        public static float BoundingRadius(EEnemyHitShape Shape, float Radius, float Length, float Width, float Margin)
        {
            switch (Shape)
            {
                case EEnemyHitShape.Circle:
                case EEnemyHitShape.Cone:
                    return Radius + Margin;
                case EEnemyHitShape.Box:
                    return (float)Math.Sqrt(Square(Length + Margin) + Square(Width * 0.5f + Margin));
                default:
                    return 0f;
            }
        }

        private static float Square(float Value) => Value * Value;
    }
}
