namespace SI.Bindable
{
    public class Bindings : Il2CppSystem.Object
    {
        public Bindings(System.IntPtr p) : base(p) { }
        public struct Key { ulong m_key; public Key(ulong k) { m_key = k; } }
        public enum NodeFlags : byte { None = 0, Temporary = 1, RequiresContext = 2 }
        public enum SetFlags { UpdateHandler = 1, ForceUpdateValue = 2 }
        public class ValueChangedCallback : Il2CppSystem.Object
        {
            public ValueChangedCallback(System.IntPtr p) : base(p) { }
            public static implicit operator ValueChangedCallback(System.Action<Key, SI.Core.TypedValue> a) { throw null; }
        }
        public Key Bind(ref Il2CppSystem.ReadOnlySpan<char> path, Il2CppSystem.Object owner, ValueChangedCallback c) { throw null; }
        public void Unbind(ref Key k, ValueChangedCallback c) { throw null; }
        public Key Set(ref Il2CppSystem.ReadOnlySpan<char> path, SI.Core.TypedValue v, NodeFlags n, SetFlags f) { throw null; }
        public void Remove(ref Key k) { throw null; }
        public SI.Core.TypedValue Get(ref Key k) { throw null; }
    }
    public class DynamicReference : SI.Core.Record { public DynamicReference() : base(System.IntPtr.Zero) { } }
    public class EmbeddedDataClickedEvent : SI.Core.EventBase
    {
        public EmbeddedDataClickedEvent() : base(System.IntPtr.Zero) { }
        public SI.Core.Record Record { set { } }
        public static SI.Core.Record PackValueInRecordForEvent(SI.Core.TypedValue v) { throw null; }
    }
    public class BindingSubsystem : Bindings { public BindingSubsystem(System.IntPtr p) : base(p) { } }
}
