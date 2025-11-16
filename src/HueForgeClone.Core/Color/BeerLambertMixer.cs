
using System;
using System.Collections.Generic;
using System.Numerics;

namespace HueForgeClone.Core.Color
{
    public static class BeerLambertMixer
    {
        /// <summary>
        /// Convert hex "#RRGGBB" to linear RGB vector (0..1 in linear space).
        /// </summary>
        public static Vector3 HexToLinear(string hex)
        {
            if (hex.StartsWith("#")) hex = hex[1..];
            byte r = Convert.ToByte(hex[0..2], 16);
            byte g = Convert.ToByte(hex[2..4], 16);
            byte b = Convert.ToByte(hex[4..6], 16);
            return new Vector3(SrgbToLinear(r/255f), SrgbToLinear(g/255f), SrgbToLinear(b/255f));
        }

        static float SrgbToLinear(float c) =>
            c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);

        static float LinearToSrgb(float c) =>
            c <= 0.0031308f ? 12.92f * c : 1.055f * (float)Math.Pow(c, 1.0/2.4) - 0.055f;

        /// <summary>
        /// Simple Beer–Lambert stack over a list of layers (bottom to top).
        /// alpha = 1/TD scaled; we keep it simple and uniform per channel for now.
        /// </summary>
        public static Vector3 MixStack(Vector3 backgroundLight, IEnumerable<(Vector3 colorLinear, double thicknessMm, double tdMm)> layers)
        {
            var I = backgroundLight;
            foreach (var (col, thickness, td) in layers)
            {
                if (td <= 0) continue;
                float alpha = (float)(1.0 / td);
                // Attenuate each channel through this layer.
                I = new Vector3(
                    I.X * (float)Math.Exp(-alpha * thickness),
                    I.Y * (float)Math.Exp(-alpha * thickness),
                    I.Z * (float)Math.Exp(-alpha * thickness)
                );
                // (Optionally bias towards the pigment color; this is intentionally minimal for now.)
                I = Vector3.Lerp(I, col, 0.0f);
            }
            return I;
        }

        public static string LinearToHex(Vector3 v)
        {
            var r = (byte)Math.Clamp((int)Math.Round(LinearToSrgb(v.X) * 255), 0, 255);
            var g = (byte)Math.Clamp((int)Math.Round(LinearToSrgb(v.Y) * 255), 0, 255);
            var b = (byte)Math.Clamp((int)Math.Round(LinearToSrgb(v.Z) * 255), 0, 255);
            return $"#{r:X2}{g:X2}{b:X2}";
        }
    }
}
