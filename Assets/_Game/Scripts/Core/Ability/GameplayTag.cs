using System;

namespace WaveWarlord.Core.Ability
{
    [Flags]
    public enum GameplayTag : ulong
    {
        None = 0,
        Stunned = 1UL << 0,
        Invulnerable = 1UL << 1,
        Attacking = 1UL << 2,
        Dodging = 1UL << 3,
        Burning = 1UL << 4,
        Dead = 1UL << 5,
    }
}
