[assembly: System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx.Unity.IL2CPP
{
    public abstract class BasePlugin
    {
        protected BasePlugin() { }
        public BepInEx.Logging.ManualLogSource Log { get { throw null; } }
        public abstract void Load();
        public T AddComponent<T>() where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase { throw null; }
    }
}
