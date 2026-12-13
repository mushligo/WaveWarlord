using System;

namespace WaveWarlord.Core.Ability
{
    public sealed class GameplayTagSet
    {
        private ulong _mask = 0;
        private readonly int[] _counts = new int[BitCount];

        private const int BitCount = 64;

        public GameplayTagSet() { }


        public void Add(GameplayTag tag)
        {
            ulong bits = (ulong)tag;
            for (int i = 0; bits != 0; i++, bits >>= 1)
            {
                ulong bit = 1UL << i;
                if ((bits & 1UL) == 0)
                {
                    continue;
                }
                _counts[i]++;
                _mask |= bit;
            }
        }

        public void Remove(GameplayTag tag)
        {
            ulong bits = (ulong)tag;
            for (int i = 0; bits != 0; i++, bits >>= 1)
            {
                ulong bit = 1UL << i;
                if ((bits & 1UL) == 0)
                {
                    continue;
                }
                if(_counts[i] == 0)
                {
                    continue;
                }
                _counts[i]--;
                if (_counts[i] == 0)
                {
                    _mask &= ~bit;
                }
            }
        }

        public bool HasAll(GameplayTag mask)
        {
            ulong bits = (ulong)mask;
            return (_mask & bits) == bits;
        }

        public bool HasAny(GameplayTag mask)
        {
            ulong bits = (ulong)mask;
            return (_mask & bits) != 0;
        }

        public bool Has(GameplayTag tag)
        {
            return tag != GameplayTag.None && HasAll(tag);
        }

        public void Clear()
        {
            _mask = 0;
            Array.Clear(_counts, 0, _counts.Length);
        }
    }
}
