using System;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public interface IColorTransform
{
    static IColorTransform Light { get; } = new IdentityColorTransform();
    static IColorTransform Dark { get; } = new InvertedColorTransform();

    Color Transform(Color original);

    private sealed class IdentityColorTransform : IColorTransform
    {
        public Color Transform(Color original) => original;
    }
    private sealed class InvertedColorTransform : IColorTransform
    {
        public double MinimumLightness { get; init; } = 0.18;
        public double MaximumLightness { get; init; } = 0.88;
        public double ChromaMultiplier { get; init; } = 0.85;

        // AI-Note: this method was LLM-generated, but matches the OKLab implementation (except for the lightness/chroma transformation in the middle).
        //          works well enough, and is self-contained to not matter too much.
        public Color Transform(Color original)
        {
            // Convert sRGB to linear RGB.
            double linearRed = ToLinear(original.R / 255.0);
            double linearGreen = ToLinear(original.G / 255.0);
            double linearBlue = ToLinear(original.B / 255.0);

            // Linear RGB to LMS (Long/Medium/Short Wavelength).
            double lmsLong = (0.4122214708 * linearRed) + (0.5363325363 * linearGreen) + (0.0514459929 * linearBlue);
            double lmsMedium = (0.2119034982 * linearRed) + (0.6806995451 * linearGreen) + (0.1073969566 * linearBlue);
            double lmsShort = (0.0883024619 * linearRed) + (0.2817188376 * linearGreen) + (0.6299787005 * linearBlue);

            // Cube roots.
            lmsLong = Math.Cbrt(lmsLong);
            lmsMedium = Math.Cbrt(lmsMedium);
            lmsShort = Math.Cbrt(lmsShort);

            // LMS to OKLab.
            double okLightness = (0.2104542553 * lmsLong) + (0.7936177850 * lmsMedium) - (0.0040720468 * lmsShort);
            double okAxisA = (1.9779984951 * lmsLong) - (2.4285922050 * lmsMedium) + (0.4505937099 * lmsShort);
            double okAxisB = (0.0259040371 * lmsLong) + (0.7827717662 * lmsMedium) - (0.8086757660 * lmsShort);

            // Transform lightness and chroma.
            okLightness = MinimumLightness + ((1.0 - okLightness) * (MaximumLightness - MinimumLightness));
            okAxisA *= ChromaMultiplier;
            okAxisB *= ChromaMultiplier;

            // OKLab to LMS.
            double lmsLongPrime = okLightness + (0.3963377774 * okAxisA) + (0.2158037573 * okAxisB);
            double lmsMediumPrime = okLightness - (0.1055613458 * okAxisA) - (0.0638541728 * okAxisB);
            double lmsShortPrime = okLightness - (0.0894841775 * okAxisA) - (1.2914855480 * okAxisB);

            lmsLongPrime = lmsLongPrime * lmsLongPrime * lmsLongPrime;
            lmsMediumPrime = lmsMediumPrime * lmsMediumPrime * lmsMediumPrime;
            lmsShortPrime = lmsShortPrime * lmsShortPrime * lmsShortPrime;

            // LMS to linear RGB.
            linearRed = (4.0767416621 * lmsLongPrime) - (3.3077115913 * lmsMediumPrime) + (0.2309699292 * lmsShortPrime);
            linearGreen = (-1.2684380046 * lmsLongPrime) + (2.6097574011 * lmsMediumPrime) - (0.3413193965 * lmsShortPrime);
            linearBlue = (-0.0041960863 * lmsLongPrime) - (0.7034186147 * lmsMediumPrime) + (1.7076147010 * lmsShortPrime);

            // Convert to sRGB and clamp.
            return Color.FromArgb(
                original.A,
                ToByte(ToSrgb(linearRed)),
                ToByte(ToSrgb(linearGreen)),
                ToByte(ToSrgb(linearBlue)));
        }

        private static double ToLinear(double value) =>
            value <= 0.04045
                ? value / 12.92
                : Math.Pow((value + 0.055) / 1.055, 2.4);

        private static double ToSrgb(double value) =>
            value <= 0.0031308
                ? 12.92 * value
                : (1.055 * Math.Pow(value, 1.0 / 2.4)) - 0.055;

        private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value * 255.0), 0, 255);
    }
}
