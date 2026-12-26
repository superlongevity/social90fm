public class ISubsystem : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
{
    public ISubsystem(System.IntPtr p) : base(p) { }
}
namespace SI.Core
{
    public class TypedValue : Il2CppSystem.Object
    {
        public TypedValue(System.IntPtr p) : base(p) { }
        public bool IsNull { get { throw null; } }
        public Il2CppSystem.Type DataType { get { throw null; } }
        public string AsString() { throw null; }
        public Il2CppSystem.Object Get() { throw null; }
    }
    public static class GameSubsystems
    {
        public static Il2CppSystem.Collections.Generic.List<ISubsystem> s_subsystems { get { throw null; } }
    }
}
