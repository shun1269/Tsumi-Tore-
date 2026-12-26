using VContainer;
using VContainer.Unity;

public class TitleSceneLifeTimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterInstance(GameContext.Shared);
        builder.RegisterComponentInHierarchy<TitleController>();
    }
}
