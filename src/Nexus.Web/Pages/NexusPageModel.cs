using Nexus.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Nexus.Web.Pages;

public abstract class NexusPageModel : AbpPageModel
{
    protected NexusPageModel()
    {
        LocalizationResourceType = typeof(NexusResource);
    }
}
