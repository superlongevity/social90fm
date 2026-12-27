[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace Il2CppSystem
{
    public class Object : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase { public Object(System.IntPtr p) : base(p) { } public static implicit operator Object(string s) { throw null; } }
    public class ValueType : Object { public ValueType(System.IntPtr p) : base(p) { } }
    public class Action : Object
    {
        public Action(System.IntPtr p) : base(p) { }
        public static implicit operator Action(System.Action a) { throw null; }
    }
    public class ReadOnlySpan<T> : Object { public ReadOnlySpan(System.IntPtr p) : base(p) { } }
    public static class MemoryExtensions { public static ReadOnlySpan<char> AsSpan(string s) { throw null; } }
    public class Type : Object
    {
        public Type(System.IntPtr p) : base(p) { }
        public string FullName { get { throw null; } }
        public static Type internal_from_handle(System.IntPtr h) { throw null; }
    }
}
namespace Il2CppSystem.Collections.Generic
{
    public class Dictionary<K, V> : Il2CppSystem.Object
    {
        public Dictionary(System.IntPtr p) : base(p) { }
        public void Add(K k, V v) { }
    }
    public class List<T> : Il2CppSystem.Object
    {
        public List(System.IntPtr p) : base(p) { }
        public int Count { get { throw null; } }
        public T this[int i] { get { throw null; } }
    }
}
