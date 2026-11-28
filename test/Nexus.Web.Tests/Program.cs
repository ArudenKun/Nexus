using Microsoft.AspNetCore.Builder;
using Nexus;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("Nexus.Web.csproj"); 
await builder.RunAbpModuleAsync<NexusWebTestModule>(applicationName: "Nexus.Web");

public partial class Program
{
}
