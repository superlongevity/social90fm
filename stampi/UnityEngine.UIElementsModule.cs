namespace UnityEngine.UIElements
{
    using Base = Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase;
    public enum Position { Relative = 0, Absolute = 1 }
    public enum FlexDirection { Column = 0, ColumnReverse = 1, Row = 2, RowReverse = 3 }
    public enum Align { Auto = 0, FlexStart = 1, Center = 2, FlexEnd = 3, Stretch = 4 }
    public enum Justify { FlexStart = 0, Center = 1, FlexEnd = 2, SpaceBetween = 3, SpaceAround = 4 }
    public enum WhiteSpace { Normal = 0, NoWrap = 1 }
    public enum DisplayStyle { Flex = 0, None = 1 }
    public enum Overflow { Visible = 0, Hidden = 1 }
    public enum StyleKeyword { Undefined = 0, Null = 1, Auto = 2, None = 3, Initial = 4 }
    public enum PickingMode { Position = 0, Ignore = 1 }
    public struct StyleLength { int v; public StyleLength(float f) { v = 0; } public StyleLength(StyleKeyword k) { throw null; } }
    public struct StyleFloat { int v; public StyleFloat(float f) { v = 0; } }
    public struct StyleColor { int v; public StyleColor(UnityEngine.Color c) { v = 0; } }
    public class StyleEnum<T> : Il2CppSystem.Object { public StyleEnum(T v) : base(System.IntPtr.Zero) { } }
    public class FontDefinition : Il2CppSystem.Object
    {
        public FontDefinition(System.IntPtr p) : base(p) { }
        public static FontDefinition FromSDFFont(UnityEngine.TextCore.Text.FontAsset f) { throw null; }
    }
    public class StyleFontDefinition : Il2CppSystem.Object { public StyleFontDefinition(FontDefinition f) : base(System.IntPtr.Zero) { } }
    public class Background : Il2CppSystem.Object
    {
        public Background(System.IntPtr p) : base(p) { }
        public UnityEngine.Texture2D texture { get { throw null; } }
    }
    public class IPanel : Base { public IPanel(System.IntPtr p) : base(p) { } }
    public class IResolvedStyle : Base { public IResolvedStyle(System.IntPtr p) : base(p) { } public Background backgroundImage { get { throw null; } } public DisplayStyle display { get { throw null; } } public FontDefinition unityFontDefinition { get { throw null; } } }
    public class IStyle : Base
    {
        public IStyle(System.IntPtr p) : base(p) { }
        public StyleEnum<Position> position { set { } }
        public StyleLength left { set { } }
        public StyleLength right { set { } }
        public StyleLength top { set { } }
        public StyleLength bottom { set { } }
        public StyleLength width { set { } }
        public StyleLength maxWidth { set { } }
        public StyleLength fontSize { set { } }
        public StyleLength letterSpacing { set { } }
        public StyleLength paddingLeft { set { } }
        public StyleLength paddingRight { set { } }
        public StyleLength paddingTop { set { } }
        public StyleLength paddingBottom { set { } }
        public StyleLength marginTop { set { } }
        public StyleLength marginBottom { set { } }
        public StyleLength borderTopLeftRadius { set { } }
        public StyleLength borderTopRightRadius { set { } }
        public StyleLength borderBottomLeftRadius { set { } }
        public StyleLength borderBottomRightRadius { set { } }
        public StyleColor backgroundColor { set { } }
        public StyleColor color { set { } }
        public StyleFloat flexGrow { set { } }
        public StyleEnum<FlexDirection> flexDirection { set { } }
        public StyleEnum<Align> alignItems { set { } }
        public StyleEnum<Justify> justifyContent { set { } }
        public StyleEnum<WhiteSpace> whiteSpace { set { } }
        public StyleEnum<Overflow> overflow { set { } }
        public StyleEnum<UnityEngine.TextAnchor> unityTextAlign { set { } }
        public StyleFontDefinition unityFontDefinition { set { } }
        public StyleLength height { set { } }
        public StyleLength minWidth { set { } }
        public StyleLength minHeight { set { } }
        public StyleLength marginLeft { set { } }
        public StyleLength marginRight { set { } }
        public StyleFloat flexShrink { set { } }
        public StyleFloat borderLeftWidth { set { } }
        public StyleFloat borderRightWidth { set { } }
        public StyleFloat borderTopWidth { set { } }
        public StyleFloat borderBottomWidth { set { } }
        public StyleColor borderBottomColor { set { } }
        public StyleEnum<DisplayStyle> display { set { } }
    }
    public class VisualElement : Il2CppSystem.Object
    {
        public VisualElement(System.IntPtr p) : base(p) { }
        public VisualElement() : base(System.IntPtr.Zero) { }
        public string name { get { throw null; } set { } }
        public bool hasHoverPseudoState { get { throw null; } }
        public bool visible { get { throw null; } }
        public Rect worldBound { get { throw null; } }
        public IPanel panel { get { throw null; } }
        public PickingMode pickingMode { set { } }
        public IStyle style { get { throw null; } }
        public IResolvedStyle resolvedStyle { get { throw null; } }
        public Hierarchy hierarchy { get { throw null; } }
        public void Add(VisualElement e) { }
        public Il2CppSystem.Collections.Generic.List<string> GetClassesForIteration() { throw null; }
        public void BringToFront() { }
        public void RemoveFromHierarchy() { }
        public class Hierarchy : Il2CppSystem.Object
        {
            public Hierarchy(System.IntPtr p) : base(p) { }
            public int childCount { get { throw null; } }
            public VisualElement this[int i] { get { throw null; } }
        }
    }
    public class TextElement : VisualElement
    {
        public TextElement(System.IntPtr p) : base(p) { }
        public TextElement() { }
        public string text { get { throw null; } set { } }
    }
    public class Label : TextElement { public Label(string t) { } }
    public class Button : TextElement
    {
        public Button() { }
        public void add_clicked(Il2CppSystem.Action a) { }
    }
    public class Image : VisualElement
    {
        public Image() { }
        public UnityEngine.Texture image { get { throw null; } set { } }
        public UnityEngine.Color tintColor { get { throw null; } }
    }
    public class UIDocument : UnityEngine.MonoBehaviour
    {
        public UIDocument(System.IntPtr p) : base(p) { }
        public VisualElement rootVisualElement { get { throw null; } }
        public float sortingOrder { get { throw null; } }
    }
}
