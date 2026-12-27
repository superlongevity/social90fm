namespace UnityEngine
{
    public class AssetBundle : Object
    {
        public AssetBundle(System.IntPtr p) : base(p) { }
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<AssetBundle> GetAllLoadedAssetBundles_Native() { throw null; }
        public static AssetBundleCreateRequest LoadFromFileAsync(string path) { throw null; }
        public AssetBundleRequest LoadAssetAsync(string name, Il2CppSystem.Type type) { throw null; }
        public void Unload(bool all) { }
    }
    public class AssetBundleCreateRequest : Il2CppSystem.Object
    {
        public AssetBundleCreateRequest(System.IntPtr p) : base(p) { }
        public AssetBundle assetBundle { get { throw null; } }
    }
    public class AssetBundleRequest : Il2CppSystem.Object
    {
        public AssetBundleRequest(System.IntPtr p) : base(p) { }
        public Object asset { get { throw null; } }
    }
}
