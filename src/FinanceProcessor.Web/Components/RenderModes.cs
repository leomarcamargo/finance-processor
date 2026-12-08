using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace FinanceProcessor.Web.Components;

public static class RenderModes
{
    /// <summary>
    /// Interactive Server without prerendering, so pages that call the API on load do it once instead of twice.
    /// </summary>
    public static readonly IComponentRenderMode InteractiveServerNoPrerender = new InteractiveServerRenderMode(prerender: false);
}
