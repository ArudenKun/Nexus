using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Nexus.Pages;

[Collection(NexusTestConsts.CollectionDefinitionName)]
public class Index_Tests : NexusWebTestBase
{
    [Fact]
    public async Task Welcome_Page()
    {
        var response = await GetResponseAsStringAsync("/");
        response.ShouldNotBeNull();
    }
}
