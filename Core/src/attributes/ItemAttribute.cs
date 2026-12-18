using GlimmerWorks.Core.Mods.Resources;
using JetBrains.Annotations;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Attributes;

[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public class ItemAttribute<T> : Attribute where T : ItemResource
{
    [UsedImplicitly]
    public Type ResourceType => typeof(T);
}