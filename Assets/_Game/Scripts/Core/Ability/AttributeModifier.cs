using System;

namespace WaveWarlord.Core.Ability
{
    public enum ModifierOp
    {
        Add,
        Multiply,
    }

    public readonly struct AttributeModifier : IEquatable<AttributeModifier>
    {
        public readonly AttributeId attribute;
        public readonly ModifierOp op;
        public readonly float value;
        public readonly int sourceId;

        public AttributeModifier(AttributeId attribute, ModifierOp op, float value, int sourceId)
        {
            this.attribute = attribute;
            this.op = op;
            this.value = value;
            this.sourceId = sourceId;
        }

        public bool Equals(AttributeModifier other)
        {
            return attribute == other.attribute && op == other.op && value.Equals(other.value) && sourceId == other.sourceId;

        }

        public override bool Equals(object obj)
        {
            return obj is AttributeModifier other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(attribute, op, value, sourceId);
        }


        public static bool operator ==(AttributeModifier left, AttributeModifier right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(AttributeModifier left, AttributeModifier right)
        {
            return !left.Equals(right);
        }
    }
}
