using UnityEngine;

namespace CatCafe.Animation
{
    public enum PlayerActionKind : byte
    {
        None = 0,
        Serve = 1,
        Pet = 2,
        Forage = 3,
        Emote = 4
    }

    /// <summary>
    /// Hợp đồng băm tham số & tên trạng thái Animator thống nhất toàn dự án (Single Source of Truth).
    /// Dùng chung cho Player_GrandAnimator, Customer_GrandAnimator và Cat_GrandAnimator.
    /// </summary>
    public static class AnimatorHashContract
    {
        public static readonly int IsMoving = Animator.StringToHash("IsMoving");
        public static readonly int Speed = Animator.StringToHash("Speed");
        public static readonly int IsSprinting = Animator.StringToHash("IsSprinting");
        public static readonly int MotionSpeed = Animator.StringToHash("MotionSpeed");
        public static readonly int Grounded = Animator.StringToHash("Grounded");

        public static readonly int Serve = Animator.StringToHash("Serve");
        public static readonly int Pet = Animator.StringToHash("Pet");
        public static readonly int Forage = Animator.StringToHash("Forage");
        public static readonly int Emote = Animator.StringToHash("Emote");
        public static readonly int EmoteIndex = Animator.StringToHash("EmoteIndex");
        public static readonly int Jump = Animator.StringToHash("Jump");

        public static readonly int IsSitting = Animator.StringToHash("IsSitting");
        public static readonly int FeelScore = Animator.StringToHash("FeelScore");
        public static readonly int Greet = Animator.StringToHash("Greet");
        public static readonly int Eat = Animator.StringToHash("Eat");
        public static readonly int IsSleeping = Animator.StringToHash("IsSleeping");
        public static readonly int SleepVariant = Animator.StringToHash("SleepVariant");
    }
}
