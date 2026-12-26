[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
namespace Il2CppInterop.Runtime
{
    public static unsafe class IL2CPP
    {
        public static System.IntPtr il2cpp_class_get_type(System.IntPtr k) { throw null; }
        public static System.IntPtr il2cpp_object_unbox(System.IntPtr o) { throw null; }
        public static System.IntPtr il2cpp_runtime_invoke(System.IntPtr m, System.IntPtr o, void** p, ref System.IntPtr e) { throw null; }
    }
    public static class Il2CppClassPointerStore<T> { public static System.IntPtr NativeClassPtr; }
}
namespace Il2CppInterop.Runtime.InteropTypes
{
    public class Il2CppObjectBase
    {
        public Il2CppObjectBase(System.IntPtr p) { }
        public System.IntPtr Pointer { get { throw null; } }
        public T TryCast<T>() where T : Il2CppObjectBase { throw null; }
    }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public abstract class Il2CppArrayBase : Il2CppObjectBase
    {
        protected Il2CppArrayBase(System.IntPtr p) : base(p) { }
        public int Length { get { throw null; } }
    }
    public abstract class Il2CppArrayBase<T> : Il2CppArrayBase
    {
        protected Il2CppArrayBase(System.IntPtr p) : base(p) { }
        public abstract T this[int i] { get; set; }
    }
    public class Il2CppReferenceArray<T> : Il2CppArrayBase<T>
    {
        public Il2CppReferenceArray(System.IntPtr p) : base(p) { }
        public override T this[int i] { get { throw null; } set { } }
    }
    public class Il2CppStructArray<T> : Il2CppArrayBase<T>
    {
        public Il2CppStructArray(System.IntPtr p) : base(p) { }
        public Il2CppStructArray(T[] a) : base(System.IntPtr.Zero) { }
        public override T this[int i] { get { throw null; } set { } }
    }
    public class Il2CppStringArray : Il2CppArrayBase<string>
    {
        public Il2CppStringArray(System.IntPtr p) : base(p) { }
        public override string this[int i] { get { throw null; } set { } }
    }
}
