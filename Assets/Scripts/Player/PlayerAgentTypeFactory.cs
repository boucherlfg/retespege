using CrashKonijn.Goap.Core;
using CrashKonijn.Goap.Runtime;

/// <summary>Defines the "Player" GOAP agent type. Add to the GoapBehaviour's factory list.</summary>
public class PlayerAgentTypeFactory : AgentTypeFactoryBase
{
    public override IAgentTypeConfig Create()
    {
        var builder = CreateBuilder("Player");
        builder.AddCapability<PlayerCapabilityFactory>();
        return builder.Build();
    }
}
