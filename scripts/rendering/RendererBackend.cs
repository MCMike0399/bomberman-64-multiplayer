using Godot;
using Bomber.Client.Startup;
namespace BlastCircuit.Rendering;

/// <summary>Observed API selection, independent of quality presets and authority.</summary>
public static class RendererBackend
{
    public const string VulkanFallbackReason = "vulkan-initialization-unavailable";
    private const string CompatibilityFallbackReason = "rendering-device-initialization-unavailable";
    public readonly record struct Selection(string RequestedDriver, string Driver, string? FallbackReason);

    public static string EngineRequestedDriver()
    {
        // Godot consumes engine switches before publishing GetCmdlineArgs().
        // Keep the selected engine API separate from the user's original intent:
        // a recovered launch selects D3D12 while its original intent remains Vulkan.
        string? selected=WindowsLaunchGuard.Argument(OS.GetCmdlineUserArgs(),"--launcher-engine-driver");
        if(OS.GetName()=="Windows"&&selected is "vulkan" or "d3d12" or "opengl3" or "opengl3_angle")return selected;
        string platform = OS.GetName() switch { "iOS" => "ios", "Windows" => "windows", "macOS" => "macos", _ => "linuxbsd" };
        string key = "rendering/rendering_device/driver." + platform;
        string requested = ProjectSettings.HasSetting(key) ? ProjectSettings.GetSetting(key).AsString() :
            ProjectSettings.GetSetting("rendering/rendering_device/driver", "vulkan").AsString();
        var arguments = OS.GetCmdlineArgs();
        for (int i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == "--rendering-driver" && i + 1 < arguments.Length) requested = arguments[++i];
            else if (arguments[i].StartsWith("--rendering-driver=", StringComparison.Ordinal)) requested = arguments[i][19..];
        }
        return requested;
    }
    /// <summary>A verified software rasterizer: Mesa's CPU device (llvmpipe/lavapipe), or
    /// Windows WARP, which Godot's D3D12 driver reports as IntegratedGpu under this exact name.</summary>
    public static bool SoftwareRasterizer=>RenderingServer.GetVideoAdapterType()==RenderingDevice.DeviceType.Cpu||
        OS.GetName()=="Windows"&&RenderingServer.GetCurrentRenderingDriverName()=="d3d12"&&
        RenderingServer.GetVideoAdapterName()=="Microsoft Basic Render Driver";
    public static string State=>RenderingServer.GetCurrentRenderingMethod()=="gl_compatibility"?"compatibility-reduced":"rendering-device";
    public static Selection Observe()
    {
        string requested=EngineRequestedDriver();
        string actual = RenderingServer.GetCurrentRenderingDriverName();
        string? reason = OS.GetName() == "Windows" && requested == "vulkan" && actual == "d3d12" ? VulkanFallbackReason : null;
        var user=OS.GetCmdlineUserArgs();
        string? launchReason=WindowsLaunchGuard.Argument(user,"--launcher-fallback-reason");
        string? intended=WindowsLaunchGuard.Argument(user,"--launcher-requested-driver");
        if(OS.GetName()=="Windows"&&actual=="d3d12")
        {
            if(intended=="vulkan"&&launchReason is VulkanFallbackReason or WindowsLaunchGuard.PreviousVulkanFailure){requested=intended;reason=launchReason;}
            else if(requested=="d3d12")reason="directx12-explicit-choice";
        }
        else if (OS.GetName()=="Windows" && (actual is "opengl3" or "opengl3_angle") &&
                 launchReason==WindowsLaunchGuard.PreviousDeviceFailures && intended=="vulkan")
        {
            requested=intended;
            reason=launchReason;
        }
        else if (OS.GetName()=="Windows" && (actual is "opengl3" or "opengl3_angle") && (requested is "vulkan" or "d3d12"))
        {
            reason=CompatibilityFallbackReason;
        }
        return new(requested, actual, reason);
    }
}
