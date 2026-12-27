namespace UnityEngine
{
    public class Object : Il2CppSystem.Object
    {
        public Object(System.IntPtr p) : base(p) { }
        public string name { get { throw null; } }
        public HideFlags hideFlags { set { } }
        public static void Destroy(Object o) { }
        public static bool operator ==(Object a, Object b) { throw null; }
        public static bool operator !=(Object a, Object b) { throw null; }
        public override bool Equals(object o) { throw null; }
        public override int GetHashCode() { throw null; }
    }
    public enum HideFlags { None = 0, HideAndDontSave = 61 }
    public class Texture : Object
    {
        public Texture(System.IntPtr p) : base(p) { }
        public int width { get { throw null; } }
        public int height { get { throw null; } }
    }
    public class RenderTexture : Texture
    {
        public RenderTexture(int w, int h, int d) : base(System.IntPtr.Zero) { }
        public static RenderTexture active { get { throw null; } set { } }
        public void Release() { }
    }
    public class Graphics { public static void Blit(Texture a, RenderTexture b) { throw null; } }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h) : base(System.IntPtr.Zero) { }
        public void ReadPixels(Rect r, int x, int y) { }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte> GetRawTextureData() { throw null; }
    }
    public class Component : Object { public Component(System.IntPtr p) : base(p) { } }
    public class Behaviour : Component { public Behaviour(System.IntPtr p) : base(p) { } }
    public class MonoBehaviour : Behaviour { public MonoBehaviour(System.IntPtr p) : base(p) { } }
    public class Resources
    {
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Object> FindObjectsOfTypeAll(Il2CppSystem.Type t) { throw null; }
    }
    public class Application { public static bool isFocused { get { throw null; } } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Rect
    {
        float m_XMin, m_YMin, m_Width, m_Height;
        public Rect(float x, float y, float w, float h) { m_XMin = x; m_YMin = y; m_Width = w; m_Height = h; }
        public float x { get { return m_XMin; } }
        public float y { get { return m_YMin; } }
        public float width { get { return m_Width; } }
        public float height { get { return m_Height; } }
    }
}
