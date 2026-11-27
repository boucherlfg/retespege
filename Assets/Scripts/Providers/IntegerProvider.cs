using System;

[Serializable]
public abstract class IntegerProvider : Provider<int> { }

[Serializable]
public class ConstantInteger : IntegerProvider, IConstantProvider
{
    public int constant;
    protected override int ResolveInternal()
    {
        return constant;
    }
}
