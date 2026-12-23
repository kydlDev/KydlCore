// BlurStrip.cs - a strip that looks like blurred text; it is drawn from numbers and holds nothing of the real text

using System;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     The game's Unity cannot blur a text, and a real blur could be read back. The strip is made once, the same for
///     every address.
/// </summary>
internal static class BlurStrip
{
    private const int Width = 200;
    private const int Height = 16;
    private const int LetterStep = 5;
    private const int WordLength = 9;
    private const float LetterSpread = 7f;
    private const float LineSpread = 14f;
    private const float Weakest = 0.55f;
    private const float Gap = 0.2f;
    private const int Pattern = 7;
    private const float PatternSteps = 14f;

    private static Texture2D _texture;

    /// <summary>White with the strip in its alpha: the box gives it the colour of the values.</summary>
    internal static Texture2D Texture()
    {
        if (_texture == null)
        {
            _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            _texture.name = "KydlCore_BlurStrip";
            _texture.hideFlags = HideFlags.HideAndDontSave;
            _texture.wrapMode = TextureWrapMode.Clamp;
            for (int i = 0; i < Width * Height; i++)
            {
                _texture.SetPixel(i % Width, i / Width, new Color(1f, 1f, 1f, Alpha(i % Width, i / Width)));
            }

            _texture.Apply();
        }

        ModLog.Verbose($"BlurStrip.Texture: returns {_texture.width} x {_texture.height}");
        return _texture;
    }

    /// <summary>How strong the strip is at a point (0 .. 1): soft letters next to each other on one line.</summary>
    internal static float Alpha(int x, int y)
    {
        double sum = 0d;
        for (int letter = x / LetterStep - 1; letter <= x / LetterStep + 1; letter++)
        {
            double away = x - (letter + 0.5d) * LetterStep;
            sum += Strength(letter) * Math.Exp(-away * away / LetterSpread);
        }

        double fromLine = y - (Height - 1) / 2d;
        float alpha = (float)Math.Min(1d, sum * Math.Exp(-fromLine * fromLine / LineSpread));
        if (CoreLog.Due("BlurStrip.Alpha", CoreLog.Brief))
        {
            ModLog.Every("BlurStrip.Alpha", CoreLog.Brief, $"BlurStrip.Alpha: ({x}, {y}), returns {alpha:0.00}");
        }

        return alpha;
    }

    private static float Strength(int letter)
    {
        int place = Math.Abs(letter);
        float strength = place % WordLength == WordLength - 1
            ? Gap
            : Weakest + place * Pattern % (int)PatternSteps / PatternSteps * (1f - Weakest);
        if (CoreLog.Due("BlurStrip.Strength", CoreLog.Brief))
        {
            ModLog.Every("BlurStrip.Strength", CoreLog.Brief,
                $"BlurStrip.Strength: letter {letter}, returns {strength:0.00}");
        }

        return strength;
    }
}
