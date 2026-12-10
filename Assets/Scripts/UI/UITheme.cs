using UnityEngine;

namespace BrainrotRun
{
    public static class UITheme
    {
        public static readonly Color Pink = Hex(0xFF4FA0);
        public static readonly Color Purple = Hex(0x7B3FD6);
        public static readonly Color DeepPurple = Hex(0x4B2390);
        public static readonly Color Yellow = Hex(0xFFD23F);
        public static readonly Color Gold = Hex(0xFFB51F);
        public static readonly Color Green = Hex(0x3DDC84);
        public static readonly Color Blue = Hex(0x2EA8FF);
        public static readonly Color Cyan = Hex(0x3EE0E8);
        public static readonly Color Red = Hex(0xFF4B5C);
        public static readonly Color Orange = Hex(0xFF8A1F);
        public static readonly Color Dark = Hex(0x2A1B3D);
        public static readonly Color Cream = Hex(0xFFF7EC);
        public static readonly Color Gray = Hex(0xB8B3C7);
        public static readonly Color DisabledGray = Hex(0x8E8A9C);
        public static readonly Color PanelTint = Hex(0xFFF3FB);
        public static readonly Color Dim = new Color(0.08f, 0.04f, 0.16f, 0.72f);

        private static Font _title, _body;

        public static Font TitleFont
        {
            get
            {
                if (_title == null) _title = Resources.Load<Font>("Fonts/LilitaOne-Regular");
                if (_title == null) _title = Fallback;
                return _title;
            }
        }

        public static Font BodyFont
        {
            get
            {
                if (_body == null) _body = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
                if (_body == null) _body = Fallback;
                return _body;
            }
        }

        private static Font Fallback => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
        }

        public static Color Darken(Color c, float k = 0.75f) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    /// <summary>Resources paths of every UI sprite (Assets/UI/Resources/UI/...).</summary>
    public static class UIPaths
    {
        public const string ButtonRounded = "UI/Buttons/btn_rounded";
        public const string ButtonFlat = "UI/Buttons/btn_flat";
        public const string ButtonCircle = "UI/Buttons/btn_circle";
        public const string ButtonTab = "UI/Buttons/btn_tab";
        public const string Panel = "UI/Panels/panel";
        public const string PanelSoft = "UI/Panels/panel_soft";
        public const string Pill = "UI/Panels/pill";
        public const string PillFill = "UI/Panels/pill_fill";
        public const string White = "UI/Panels/white";
        public const string GradientV = "UI/Panels/gradient_v";
        public const string Pattern = "UI/Backgrounds/pattern";
        public const string LoadingScreen = "UI/Backgrounds/loading_screen";
        public const string MenuBackground = "UI/Backgrounds/menu_background";
        public const string Rays = "UI/FX/ui_rays";
        public const string Glow = "UI/FX/ui_glow";
        public const string Logo = "UI/Logo/logo";
        public const string LogoSmall = "UI/Logo/logo_small";
        public const string BadgeDot = "UI/Icons/badge_dot";
        public const string IconCoin = "UI/Icons/icon_coin";
        public const string IconChest = "UI/Icons/icon_chest";
        public const string IconGift = "UI/Icons/icon_gift_box";
        public const string IconCoinPile = "UI/Icons/icon_coin_pile";
        public const string Confetti = "UI/FX/ui_glow";

        public static string Icon(string name) => "UI/Icons/icon_" + name;
        public static string Character(string id, string skin) => "UI/Characters/char_" + id + "_" + skin;
        public static string PowerUp(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Magnet: return "UI/PowerUps/pu_magnet";
                case PowerUpType.Shield: return "UI/PowerUps/pu_shield";
                case PowerUpType.Turbo: return "UI/PowerUps/pu_turbo";
                default: return "UI/PowerUps/pu_multiplier";
            }
        }
    }
}
