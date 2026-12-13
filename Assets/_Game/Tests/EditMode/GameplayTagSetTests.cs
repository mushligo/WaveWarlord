using NUnit.Framework;
using WaveWarlord.Core.Ability;

namespace WaveWarlord.Core.Tests
{
    public class GameplayTagSetTests
    {
        [Test]
        public void AddAndRemove_SingleTag_TogglesPresence()
        {
            var set = new GameplayTagSet();

            Assert.That(set.Has(GameplayTag.Stunned), Is.False);

            set.Add(GameplayTag.Stunned);
            Assert.That(set.Has(GameplayTag.Stunned), Is.True);

            set.Remove(GameplayTag.Stunned);
            Assert.That(set.Has(GameplayTag.Stunned), Is.False);
        }

        [Test]
        public void Add_SameTagTwice_RequiresTwoRemovesToClear()
        {
            var set = new GameplayTagSet();

            set.Add(GameplayTag.Stunned);
            set.Add(GameplayTag.Stunned);

            set.Remove(GameplayTag.Stunned);
            Assert.That(set.Has(GameplayTag.Stunned), Is.True);

            set.Remove(GameplayTag.Stunned);
            Assert.That(set.Has(GameplayTag.Stunned), Is.False);
        }

        [Test]
        public void Remove_WhenNotPresent_DoesNotUnderflowCount()
        {
            var set = new GameplayTagSet();

            set.Remove(GameplayTag.Burning);
            set.Remove(GameplayTag.Burning);

            set.Add(GameplayTag.Burning);
            Assert.That(set.Has(GameplayTag.Burning), Is.True);

            set.Remove(GameplayTag.Burning);
            Assert.That(set.Has(GameplayTag.Burning), Is.False);
        }

        [Test]
        public void AddAndRemove_CombinedMask_UpdatesEachBitIndependently()
        {
            var set = new GameplayTagSet();

            set.Add(GameplayTag.Stunned | GameplayTag.Burning);
            set.Add(GameplayTag.Burning);

            set.Remove(GameplayTag.Stunned | GameplayTag.Burning);

            Assert.That(set.Has(GameplayTag.Stunned), Is.False);
            Assert.That(set.Has(GameplayTag.Burning), Is.True);
        }

        [Test]
        public void HasAll_And_HasAny_EvaluateMaskCombinationsCorrectly()
        {
            var set = new GameplayTagSet();
            set.Add(GameplayTag.Attacking | GameplayTag.Burning);

            Assert.That(set.HasAll(GameplayTag.Attacking | GameplayTag.Burning), Is.True);
            Assert.That(set.HasAll(GameplayTag.Attacking | GameplayTag.Stunned), Is.False);
            Assert.That(set.HasAny(GameplayTag.Stunned | GameplayTag.Burning), Is.True);
            Assert.That(set.HasAny(GameplayTag.Stunned | GameplayTag.Invulnerable), Is.False);
            Assert.That(set.Has(GameplayTag.Attacking | GameplayTag.Burning), Is.True);
            Assert.That(set.Has(GameplayTag.Attacking | GameplayTag.Stunned), Is.False);
        }

        [Test]
        public void Query_NoneTag_MatchesExpectedSemantics()
        {
            var set = new GameplayTagSet();

            set.Add(GameplayTag.None);
            set.Remove(GameplayTag.None);

            Assert.That(set.Has(GameplayTag.None), Is.False);
            Assert.That(set.HasAll(GameplayTag.None), Is.True);
            Assert.That(set.HasAny(GameplayTag.None), Is.False);
        }

        [Test]
        public void AddAndRemove_HighestBit63_WorksWithoutTruncation()
        {
            var set = new GameplayTagSet();
            var highestBitTag = (GameplayTag)(1UL << 63);

            set.Add(highestBitTag);
            Assert.That(set.Has(highestBitTag), Is.True);

            set.Remove(highestBitTag);
            Assert.That(set.Has(highestBitTag), Is.False);
        }

        [Test]
        public void Clear_ResetsMaskAndRefCounts()
        {
            var set = new GameplayTagSet();
            set.Add(GameplayTag.Stunned);
            set.Add(GameplayTag.Stunned);
            set.Add(GameplayTag.Invulnerable);

            set.Clear();

            Assert.That(set.HasAny(GameplayTag.Stunned | GameplayTag.Invulnerable), Is.False);

            // 验证内部计数也被清零，而非只清了掩码
            set.Add(GameplayTag.Stunned);
            set.Remove(GameplayTag.Stunned);
            Assert.That(set.Has(GameplayTag.Stunned), Is.False);
        }
    }
}
