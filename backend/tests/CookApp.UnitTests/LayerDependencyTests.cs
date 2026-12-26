using Microsoft.Extensions.DependencyModel;

namespace CookApp.UnitTests;

public class LayerDependencyTests
{
    [Theory]
    [InlineData("CookApp.Domain")]
    [InlineData("CookApp.Application", "CookApp.Domain")]
    public void InnerLayersReferenceOnlyExpectedProjects(string layer, params string[] expected)
    {
        var context = DependencyContext.Load(typeof(LayerDependencyTests).Assembly);
        Assert.NotNull(context);

        var project = Assert.Single(context.RuntimeLibraries, library => library.Name == layer);
        var references = project.Dependencies
            .Select(dependency => dependency.Name)
            .Where(name => name.StartsWith("CookApp.", StringComparison.Ordinal));

        Assert.Equal(expected, references);
    }
}
