using System;
using System.Collections.Generic;


namespace WaveWarlord.Core.Ability
{
    public sealed class AttributeSet
    {
        private const int AttributeCount = (int)AttributeId.Count;

        private readonly float[] _baseValues = new float[AttributeCount];
        private readonly float[] _currentValues = new float[AttributeCount];
        private readonly bool[] _dirty = new bool[AttributeCount];

        private readonly List<AttributeModifier> _modifiers = new List<AttributeModifier>();

        // 标记属性为脏，表示需要重新计算当前值
        private void MarkDirty(AttributeId id)
        {
            _dirty[(int)id] = true;

            if (id == AttributeId.MaxHp)
            {
                _dirty[(int)AttributeId.Hp] = true;
            }
        }

        public float GetBase(AttributeId id)
        {
            return _baseValues[(int)id];
        }

        public float SetBase(AttributeId id, float value)
        {
            _baseValues[(int)id] = value;
            MarkDirty(id);
            return value;
        }

        public float GetCurrent(AttributeId id)
        {
            int index = (int)id;
            if (_dirty[index])
            {
                Recalculate(id);
                
            }
            return _currentValues[index];
        }

        private void Recalculate(AttributeId id)
        {
            float baseValue = _baseValues[(int)id];
            float addSum = 0f;
            float mulSum = 0f;

            foreach(var modifier in _modifiers)
            {
                if(modifier.attribute == id)
                {
                    switch (modifier.op)
                    {
                        case ModifierOp.Add:
                            addSum += modifier.value;
                            break;
                        case ModifierOp.Multiply:
                            mulSum += modifier.value;
                            break;
                    }


                }
            }

            float value = (baseValue + addSum) * (1f + mulSum);

            value = OnPreAttributeChange(id, value);

            _currentValues[(int)id] = value;
            _dirty[(int)id] = false;
            OnPostAttributeChange(id, value);
        }

        private float OnPreAttributeChange(AttributeId id, float value)
        {
            if (id == AttributeId.Hp)
            {
                float maxHp = GetCurrent(AttributeId.MaxHp);
                return Math.Clamp(value, 0f, maxHp);
            }

            return Math.Max(0f, value);
        }

        private void OnPostAttributeChange(AttributeId id, float newValue)
        {
            if (id == AttributeId.MaxHp && _baseValues[(int)AttributeId.Hp] > newValue)
            {
                _baseValues[(int)AttributeId.Hp] = newValue;
                MarkDirty(AttributeId.Hp);
            }
        }

        public void AddModifier(AttributeModifier modifier)
        {
            _modifiers.Add(modifier);
            MarkDirty(modifier.attribute);
        }

        public bool RemoveModifier(AttributeModifier modifier)
        {
            if (!_modifiers.Remove(modifier))
            {
                return false;
            }
            MarkDirty(modifier.attribute);
            return true;
        }

        public int RemoveModifiersBySource(int sourceId)
        {
            int removed = 0;
            for(int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (_modifiers[i].sourceId == sourceId)
                {
                    MarkDirty(_modifiers[i].attribute);
                    _modifiers.RemoveAt(i);
                    removed++;
                }
            }

            return removed;
        }
    }
}
