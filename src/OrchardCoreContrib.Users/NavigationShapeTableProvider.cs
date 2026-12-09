using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Navigation;

namespace OrchardCoreContrib.Users;

public class NavigationShapeTableProvider : IShapeTableProvider
{
    public ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("NavigationItemLink")
            .OnDisplaying(ctx =>
            {
                if(ctx.Shape.Properties["Item"] is MenuItem item)
                {
                    if (item.Id == "revertImpersonation")
                    {
                        ctx.Shape.Metadata.Alternates.Add("NavigationItemLink__revertImpersonation");
                    }
                }
            });

        return ValueTask.CompletedTask;
    }
}
