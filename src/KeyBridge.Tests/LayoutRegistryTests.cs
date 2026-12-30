using KeyBridge.Core.Layouts;

namespace KeyBridge.Tests;

public sealed class LayoutRegistryTests
{
    [Fact]
    public void Registry_ContainsAllBuiltInLayouts()
    {
        var registry = new LayoutRegistry();
        Assert.NotNull(registry.GetById(BuiltInLayouts.EnglishUsId));
        Assert.NotNull(registry.GetById(BuiltInLayouts.EnglishGbId));
        Assert.NotNull(registry.GetById(BuiltInLayouts.Arabic101Id));
        Assert.NotNull(registry.GetById(BuiltInLayouts.Arabic102Id));
    }

    [Fact]
    public void Registry_FindByKlidOrLangId_FallsBackToPrimaryLanguage()
    {
        var registry = new LayoutRegistry();
        // 0x0C01 = Arabic (Egypt) -> should match Arabic (101) (primary lang 0x0001)
        var found = registry.FindByKlidOrLangId("00000C01", 0x0C01);
        Assert.NotNull(found);
        Assert.Equal(BuiltInLayouts.Arabic101Id, found.Id);
    }
}
