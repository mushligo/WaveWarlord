using NUnit.Framework;
using WaveWarlord.Core.Ability;

namespace WaveWarlord.Core.Tests
{
    public class AttributeSetTests
    {
        [Test]
        public void SetBase_UpdatesBaseAndCurrent()
        {
            var set = new AttributeSet();

            set.SetBase(AttributeId.Attack, 25f);
            set.SetBase(AttributeId.MoveSpeed, 6.5f);

            Assert.That(set.GetBase(AttributeId.Attack), Is.EqualTo(25f));
            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(25f));
            Assert.That(set.GetCurrent(AttributeId.MoveSpeed), Is.EqualTo(6.5f));
        }

        [Test]
        public void Modifiers_AddAndMultiply_FollowDeterministicFormulaRegardlessOfOrder()
        {
            var setA = new AttributeSet();
            setA.SetBase(AttributeId.Attack, 100f);
            setA.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 20f, 1));
            setA.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Multiply, 0.5f, 2));
            setA.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Multiply, 0.25f, 3));

            var setB = new AttributeSet();
            setB.SetBase(AttributeId.Attack, 100f);
            setB.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Multiply, 0.25f, 3));
            setB.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Multiply, 0.5f, 2));
            setB.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 20f, 1));

            // (100 + 20) * (1 + 0.5 + 0.25) = 120 * 1.75 = 210
            Assert.That(setA.GetCurrent(AttributeId.Attack), Is.EqualTo(210f).Within(1e-4f));
            Assert.That(setB.GetCurrent(AttributeId.Attack), Is.EqualTo(210f).Within(1e-4f));
        }

        [Test]
        public void RemoveModifier_RemovesSingleMatchingInstance_AndReturnsFalseWhenMissing()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.Attack, 100f);
            var mod = new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 15f, 10);

            set.AddModifier(mod);
            set.AddModifier(mod);

            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(130f));

            Assert.That(set.RemoveModifier(mod), Is.True);
            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(115f));

            Assert.That(set.RemoveModifier(mod), Is.True);
            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(100f));

            Assert.That(set.RemoveModifier(mod), Is.False);
        }

        [Test]
        public void RemoveModifiersBySource_RemovesAllFromTargetSourceOnly()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.Attack, 100f);
            set.SetBase(AttributeId.MoveSpeed, 10f);

            const int buffSourceA = 101;
            const int buffSourceB = 202;

            set.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 20f, buffSourceA));
            set.AddModifier(new AttributeModifier(AttributeId.MoveSpeed, ModifierOp.Multiply, -0.2f, buffSourceA));
            set.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 5f, buffSourceB));

            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(125f));
            Assert.That(set.GetCurrent(AttributeId.MoveSpeed), Is.EqualTo(8f).Within(1e-4f));

            int removed = set.RemoveModifiersBySource(buffSourceA);

            Assert.That(removed, Is.EqualTo(2));
            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(105f));
            Assert.That(set.GetCurrent(AttributeId.MoveSpeed), Is.EqualTo(10f).Within(1e-4f));
            Assert.That(set.RemoveModifiersBySource(buffSourceA), Is.EqualTo(0));
        }

        [Test]
        public void Attributes_NegativeResults_AreClampedToZero_WithoutThrowingOnHp()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.MoveSpeed, 6f);
            set.SetBase(AttributeId.Shield, 10f);
            set.SetBase(AttributeId.MaxHp, 100f);
            set.SetBase(AttributeId.Hp, 50f);

            // 两个 -60% 减速叠加后乘区为 -0.2，移速必须钳制为 0 而非倒走
            set.AddModifier(new AttributeModifier(AttributeId.MoveSpeed, ModifierOp.Multiply, -0.6f, 1));
            set.AddModifier(new AttributeModifier(AttributeId.MoveSpeed, ModifierOp.Multiply, -0.6f, 2));
            set.AddModifier(new AttributeModifier(AttributeId.Shield, ModifierOp.Add, -50f, 3));
            // MaxHp 被压到负数时必须钳制为 0，且后续查询 Hp 不能因 min > max 抛异常
            set.AddModifier(new AttributeModifier(AttributeId.MaxHp, ModifierOp.Add, -200f, 4));

            Assert.That(set.GetCurrent(AttributeId.MoveSpeed), Is.EqualTo(0f));
            Assert.That(set.GetCurrent(AttributeId.Shield), Is.EqualTo(0f));
            Assert.That(set.GetCurrent(AttributeId.MaxHp), Is.EqualTo(0f));
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(0f));
        }

        [Test]
        public void Hp_IsClampedBetweenZeroAndMaxHp()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.MaxHp, 100f);

            set.SetBase(AttributeId.Hp, 150f);
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(100f));

            set.SetBase(AttributeId.Hp, -30f);
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(0f));
        }

        [Test]
        public void MaxHpBuffRemoved_ClampsCurrentHpToNewMaxHp()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.MaxHp, 100f);

            var maxHpBuff = new AttributeModifier(AttributeId.MaxHp, ModifierOp.Add, 50f, 500);
            set.AddModifier(maxHpBuff);
            set.SetBase(AttributeId.Hp, 150f);

            Assert.That(set.GetCurrent(AttributeId.MaxHp), Is.EqualTo(150f));
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(150f));

            set.RemoveModifiersBySource(500);

            Assert.That(set.GetCurrent(AttributeId.MaxHp), Is.EqualTo(100f));
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(100f));
        }

        [Test]
        public void ReapplyingMaxHpBuff_AfterExpiration_DoesNotRestoreLostHp()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.MaxHp, 100f);

            var maxHpBuff = new AttributeModifier(AttributeId.MaxHp, ModifierOp.Add, 50f, 600);
            set.AddModifier(maxHpBuff);
            set.SetBase(AttributeId.Hp, 150f);
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(150f));

            // Buff 失效后，当前血量应被压回 100
            set.RemoveModifiersBySource(600);
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(100f));

            // 再次挂上同样的 MaxHp Buff，血量不应凭空跳回 150
            set.AddModifier(maxHpBuff);
            Assert.That(set.GetCurrent(AttributeId.MaxHp), Is.EqualTo(150f));
            Assert.That(set.GetCurrent(AttributeId.Hp), Is.EqualTo(100f));
        }

        [Test]
        public void ModifyingOneAttribute_DoesNotCorruptUnrelatedAttributes()
        {
            var set = new AttributeSet();
            set.SetBase(AttributeId.Attack, 40f);
            set.SetBase(AttributeId.Defense, 12f);

            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(40f));
            Assert.That(set.GetCurrent(AttributeId.Defense), Is.EqualTo(12f));

            set.AddModifier(new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 10f, 1));

            Assert.That(set.GetCurrent(AttributeId.Attack), Is.EqualTo(50f));
            Assert.That(set.GetCurrent(AttributeId.Defense), Is.EqualTo(12f));
        }

        [Test]
        public void AttributeModifier_Equality_MatchesAllFourFields()
        {
            var a = new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 10f, 1);
            var b = new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 10f, 1);
            var differentSource = new AttributeModifier(AttributeId.Attack, ModifierOp.Add, 10f, 2);

            Assert.That(a == b, Is.True);
            Assert.That(a != differentSource, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }
    }
}
