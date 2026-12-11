using System;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class BossTargetAttribute : Attribute
{
    public Define.BossType BossType { get; }

    public BossTargetAttribute(Define.BossType bossType)
    {
        BossType = bossType;
    }
}
