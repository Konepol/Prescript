using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The art bible's palette: the single source for every color in the project.
    /// Style: grimy Backstreets from afternoon sun to rain-soaked night. Desaturated blue-gray city, black, white and gold
    /// Index figures. Gold appears only where a Prescript points (slips, the thread, cloak trim).
    /// Mood: dim cool moonlight through overcast, warm sodium pools, fog that cuts sight short.
    /// </summary>
    public static class Palette
    {
        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Environment: desaturated blue-gray Backstreets
        public static readonly Color Asphalt = Hex("#22262D");
        public static readonly Color AsphaltWorn = Hex("#2A2E35");
        public static readonly Color Sidewalk = Hex("#3E434B");
        public static readonly Color Concrete = Hex("#4A505A");
        public static readonly Color ConcreteDark = Hex("#353A43");
        public static readonly Color Brick = Hex("#4B4442");
        public static readonly Color Trim = Hex("#2B2F36");
        public static readonly Color Metal = Hex("#3A3F47");
        public static readonly Color Steel = Hex("#AEB6C0");
        public static readonly Color Rust = Hex("#5A4636");
        public static readonly Color HairSilver = Hex("#A2A7AF");
        public static readonly Color Glass = Hex("#151A21");
        public static readonly Color Shadow = Hex("#0E1116");
        public static readonly Color NightSky = Hex("#0B0E13");
        public static readonly Color Fog = Hex("#1C232D");
        public static readonly Color AmbientSky = Hex("#3B4862");
        public static readonly Color AmbientEquator = Hex("#283040");
        public static readonly Color AmbientGround = Hex("#15171C");

        // Time of day: afternoon sun, golden hour, dusk under a heavy sky (night uses the colors above)
        public static readonly Color SunAfternoon = Hex("#FFF0DA");
        public static readonly Color SkyAfternoon = Hex("#A7B3C1");
        public static readonly Color FogAfternoon = Hex("#97A3B1");
        public static readonly Color AmbientSkyDay = Hex("#8C9CB2");
        public static readonly Color AmbientEquatorDay = Hex("#6A717C");
        public static readonly Color AmbientGroundDay = Hex("#2C2B2A");
        public static readonly Color SunGolden = Hex("#FFAE63");
        public static readonly Color SkyGolden = Hex("#D3A577");
        public static readonly Color FogGolden = Hex("#B9967A");
        public static readonly Color AmbientSkyGolden = Hex("#9C8B7C");
        public static readonly Color AmbientEquatorGolden = Hex("#77645A");
        public static readonly Color AmbientGroundGolden = Hex("#2E2622");
        public static readonly Color SunDusk = Hex("#7C6C96");
        public static readonly Color SkyDusk = Hex("#383B4E");
        public static readonly Color FogDusk = Hex("#3A3C4E");
        public static readonly Color AmbientSkyDusk = Hex("#4A4E66");
        public static readonly Color AmbientEquatorDusk = Hex("#383646");
        public static readonly Color AmbientGroundDusk = Hex("#19191F");

        // The Index: black, white, gold
        public static readonly Color CloakWhite = Hex("#E4E2DB");
        public static readonly Color FormalBlack = Hex("#16171B");
        public static readonly Color Skin = Hex("#B59C88");
        public static readonly Color Gold = Hex("#D9A441");

        // Prescript slip
        public static readonly Color Paper = Hex("#EFE6CF");
        public static readonly Color Ink = Hex("#1B1A17");
        public static readonly Color InkRed = Hex("#6E2A2A");

        // Light sources
        public static readonly Color Sodium = Hex("#FFB25E");
        public static readonly Color Moon = Hex("#7F93B5");
        public static readonly Color WindowWarm = Hex("#D99A5B");
        public static readonly Color NeonTeal = Hex("#3FB8C2");
        public static readonly Color NeonRose = Hex("#B8577E");
        public static readonly Color BakeryWarm = Hex("#FFC98A");
        public static readonly Color SignalRed = Hex("#C23B2E");
        public static readonly Color SignalAmber = Hex("#E59A2F");
        public static readonly Color SignalGreen = Hex("#4FC27A");

        // People and factions
        public static readonly Color ThumbCrimson = Hex("#5C1F22");
        public static readonly Color ThumbUniform = Hex("#26231F");
        public static readonly Color LocalCoat = Hex("#3B3E44");
        public static readonly Color LocalCoatAlt = Hex("#4A4540");
        public static readonly Color Apron = Hex("#8C7F6A");
        public static readonly Color Bread = Hex("#A8814F");
        public static readonly Color Bronze = Hex("#5E4A2E");
        public static readonly Color DogCoat = Hex("#6B5A47");
        public static readonly Color Shawl = Hex("#5D5148");

        public static readonly Color None = new Color(0f, 0f, 0f, 0f);
        public static readonly Color Unlit = new Color(0f, 0f, 0f, 1f);

        public static Color HDR(Color c, float intensity) =>
            new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
