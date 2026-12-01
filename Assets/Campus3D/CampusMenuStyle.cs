using UnityEngine;

namespace KubGU.ThreeD {
    internal static class CampusMenuStyle {
        static Texture2D normal, hover, pressed, gold, goldHover;

        public static GUIStyle Button(int size, bool primary = false) {
            if (!normal) {
                normal = ColorChip(new Color(.13f,.23f,.28f));
                hover = ColorChip(new Color(.17f,.34f,.39f));
                pressed = ColorChip(new Color(.08f,.17f,.20f));
                gold = ColorChip(new Color(.72f,.56f,.28f));
                goldHover = ColorChip(new Color(.86f,.68f,.38f));
            }
            var style = new GUIStyle {
                fontSize = size, fontStyle = FontStyle.Bold, wordWrap = true,
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12,12,5,5)
            };
            style.normal.background = primary ? gold : normal;
            style.hover.background = primary ? goldHover : hover;
            style.active.background = pressed;
            style.focused.background = style.hover.background;
            style.normal.textColor = style.hover.textColor = style.focused.textColor =
                primary ? new Color(.09f,.12f,.12f) : Color.white;
            style.active.textColor = Color.white;
            return style;
        }

        static Texture2D ColorChip(Color color) {
            var texture = new Texture2D(1,1,TextureFormat.RGBA32,false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0,0,color);
            texture.Apply(false,true);
            return texture;
        }
    }
}
