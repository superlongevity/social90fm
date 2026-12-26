namespace SI.Marshalling
{
    public struct BlittableString { int v; public static implicit operator string(BlittableString s) { throw null; } }
}
