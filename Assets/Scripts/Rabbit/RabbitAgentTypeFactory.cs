using CrashKonijn.Goap.Core;
using CrashKonijn.Goap.Runtime;

/// <summary>Defines the "Rabbit" GOAP agent type. Add to the GoapBehaviour's factory list.</summary>
public class RabbitAgentTypeFactory : AgentTypeFactoryBase
{
    public override IAgentTypeConfig Create()
    {
        var builder = CreateBuilder("Rabbit");
        builder.AddCapability<RabbitCapabilityFactory>();
        return builder.Build();
    }
}
