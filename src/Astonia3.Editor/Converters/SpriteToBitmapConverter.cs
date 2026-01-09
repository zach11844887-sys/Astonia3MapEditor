using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Astonia3.Editor.Core.Models.Sprites;
using SkiaSharp;

namespace Astonia3.Editor.Converters;

/// <summary>
/// Converts a Sprite's SKBitmap to an Avalonia Bitmap for display in UI.
/// Includes caching to avoid repeated conversions.
/// </summary>
public class SpriteToBitmapConverter : IValueConverter
{
    // Cache converted bitmaps to avoid repeated conversion
    private static readonly ConcurrentDictionary<int, Bitmap?> _cache = new();
    private static readonly object _cacheLock = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not Sprite sprite || sprite.Bitmap == null)
            return null;

        // Check cache first
        if (_cache.TryGetValue(sprite.Id, out var cached))
            return cached;

        try
        {
            // Convert SKBitmap to Avalonia Bitmap
            var avBitmap = ConvertToBitmap(sprite.Bitmap);
            _cache[sprite.Id] = avBitmap;
            return avBitmap;
        }
        catch
        {
            _cache[sprite.Id] = null;
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    private static Bitmap? ConvertToBitmap(SKBitmap skBitmap)
    {
        if (skBitmap == null)
            return null;

        using var image = SKImage.FromBitmap(skBitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream();
        data.SaveTo(stream);
        stream.Position = 0;

        return new Bitmap(stream);
    }

    /// <summary>
    /// Clear the bitmap cache (call when sprites are reloaded)
    /// </summary>
    public static void ClearCache()
    {
        foreach (var bitmap in _cache.Values)
        {
            bitmap?.Dispose();
        }
        _cache.Clear();
    }
}
