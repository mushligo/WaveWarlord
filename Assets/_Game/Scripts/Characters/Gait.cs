namespace WaveWarlord.Characters
{
    /// <summary>
    /// 移动步态：大脑只表达“想怎么走”，具体速度由 CharacterMotor 按身体能力决定。
    /// 默认值为 Walk（枚举首项）。
    /// </summary>
    public enum Gait
    {
        Walk,
        Sprint
    }
}
