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
        public static TypedValue CreateCopyFrom(TypedValue v) { throw null; }
    }
    public class Record : Il2CppSystem.Collections.Generic.Dictionary<uint, TypedValue> { public Record(System.IntPtr p) : base(p) { } }
    public class ResourceHandle<T> : Il2CppSystem.ValueType
    {
        public ResourceHandle(System.IntPtr p) : base(p) { }
        public bool IsCompleted { get { throw null; } }
        public T Result { get { throw null; } }
        public void Release() { }
    }
    public class ResourcesSubsystem : Il2CppSystem.Object
    {
        public ResourcesSubsystem(System.IntPtr p) : base(p) { }
        public class LoadComplete<T> : Il2CppSystem.Object { public LoadComplete(System.IntPtr p) : base(p) { } }
        public static ResourceHandle<T> LoadAssetAsync<T>(Il2CppSystem.Object key, LoadComplete<T> fatto, Il2CppSystem.Object dati) { throw null; }
    }
    public class EventBase : Il2CppSystem.Object { public EventBase(System.IntPtr p) : base(p) { } }
    public class EventSubsystem : Il2CppSystem.Object
    {
        public EventSubsystem(System.IntPtr p) : base(p) { }
        public void SendEvent(EventBase e) { }
    }
    public static class GameSubsystems
    {
        public static Il2CppSystem.Collections.Generic.List<ISubsystem> s_subsystems { get { throw null; } }
    }
}
