[assembly: System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx
{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class BepInPlugin : System.Attribute { public BepInPlugin(string guid, string name, string version) { } }
    public static class Paths { public static string GameRootPath { get { throw null; } } public static string PluginPath { get { throw null; } } }
}
namespace BepInEx.Logging
{
    public class ManualLogSource { public void LogInfo(object d) { } public void LogError(object d) { } }
}
