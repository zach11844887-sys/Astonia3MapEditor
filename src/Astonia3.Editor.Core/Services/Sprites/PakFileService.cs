using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.IO.Compression;
using SkiaSharp;
using Astonia3.Editor.Core.Models.Sprites;

namespace Astonia3.Editor.Core.Services.Sprites;

/// <summary>
/// Service for loading sprites from Astonia 3 .pak files.
///
/// PAK file format (based on analysis):
/// - Header: Magic bytes + metadata
/// - Index: Entries with sprite ID, offset, size
/// - Data: PNG images or raw pixel data
/// </summary>
public class PakFileService : IPakFileService, IDisposable
{
    private readonly ConcurrentDictionary<int, Sprite> _sprites = new();

    public int LoadedSpriteCount => _sprites.Count;

    public async Task<Dictionary<int, Sprite>> LoadPakAsync(string filePath)
    {
        var sprites = new Dictionary<int, Sprite>();

        if (!File.Exists(filePath))
            return sprites;

        try
        {
            var data = await File.ReadAllBytesAsync(filePath);
            var pakName = Path.GetFileName(filePath);

            // Try to detect format and parse accordingly
            if (data.Length < 8)
                return sprites;

            // Check for PNG signature at the start (some pak files are just PNG containers)
            if (IsPngSignature(data, 0))
            {
                // Single PNG file - extract sprite ID from filename
                var spriteId = ParseSpriteIdFromFilename(pakName);
                var sprite = LoadPngSprite(data, 0, data.Length, spriteId, pakName);
                if (sprite != null)
                {
                    sprites[spriteId] = sprite;
                }
            }
            else
            {
                // Try indexed pak format
                sprites = ParseIndexedPak(data, pakName);
            }

            // Add to global cache
            foreach (var (id, sprite) in sprites)
            {
                _sprites[id] = sprite;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading pak {filePath}: {ex.Message}");
        }

        return sprites;
    }

    private Dictionary<int, Sprite> ParseIndexedPak(byte[] data, string pakName)
    {
        var sprites = new Dictionary<int, Sprite>();

        // Astonia pak format appears to be:
        // [4 bytes] magic/header
        // [4 bytes] unknown
        // Then repeating entries of:
        // [4 bytes] offset or sprite data
        // We need to scan for PNG signatures within the file

        int position = 0;
        int spriteIdBase = ParseSpriteIdFromFilename(pakName);
        int spriteIndex = 0;

        while (position < data.Length - 8)
        {
            // Look for PNG signature
            if (IsPngSignature(data, position))
            {
                // Find the end of this PNG (look for IEND chunk)
                int pngEnd = FindPngEnd(data, position);
                if (pngEnd > position)
                {
                    int pngLength = pngEnd - position;
                    int spriteId = spriteIdBase + spriteIndex;

                    var sprite = LoadPngSprite(data, position, pngLength, spriteId, pakName);
                    if (sprite != null)
                    {
                        sprites[spriteId] = sprite;
                        spriteIndex++;
                    }

                    position = pngEnd;
                    continue;
                }
            }

            position++;
        }

        // If no PNGs found, try loading from extracted folder
        if (sprites.Count == 0)
        {
            var extractedFolder = Path.Combine(
                Path.GetDirectoryName(pakName) ?? "",
                Path.GetFileNameWithoutExtension(pakName)
            );

            if (Directory.Exists(extractedFolder))
            {
                foreach (var pngFile in Directory.GetFiles(extractedFolder, "*.png"))
                {
                    var fileName = Path.GetFileNameWithoutExtension(pngFile);
                    // Try decimal first (primary format), then hex as fallback
                    if (int.TryParse(fileName, out int spriteId) ||
                        int.TryParse(fileName, System.Globalization.NumberStyles.HexNumber, null, out spriteId))
                    {
                        try
                        {
                            var bitmap = SKBitmap.Decode(pngFile);
                            if (bitmap != null)
                            {
                                var (offsetX, offsetY) = CalculateSpriteOffset(spriteId, bitmap.Width, bitmap.Height, bitmap);
                                sprites[spriteId] = new Sprite
                                {
                                    Id = spriteId,
                                    Width = bitmap.Width,
                                    Height = bitmap.Height,
                                    OffsetX = offsetX,
                                    OffsetY = offsetY,
                                    Bitmap = bitmap,
                                    SourcePak = pakName,
                                    HasAlpha = bitmap.AlphaType != SKAlphaType.Opaque
                                };
                            }
                        }
                        catch { }
                    }
                }
            }
        }

        return sprites;
    }

    private static bool IsPngSignature(byte[] data, int offset)
    {
        if (offset + 8 > data.Length)
            return false;

        // PNG signature: 89 50 4E 47 0D 0A 1A 0A
        return data[offset] == 0x89 &&
               data[offset + 1] == 0x50 &&
               data[offset + 2] == 0x4E &&
               data[offset + 3] == 0x47 &&
               data[offset + 4] == 0x0D &&
               data[offset + 5] == 0x0A &&
               data[offset + 6] == 0x1A &&
               data[offset + 7] == 0x0A;
    }

    private static int FindPngEnd(byte[] data, int start)
    {
        // Look for IEND chunk: 00 00 00 00 49 45 4E 44 AE 42 60 82
        // The IEND chunk is always at the end of a PNG
        for (int i = start + 8; i < data.Length - 12; i++)
        {
            if (data[i] == 0x49 && // I
                data[i + 1] == 0x45 && // E
                data[i + 2] == 0x4E && // N
                data[i + 3] == 0x44 && // D
                data[i + 4] == 0xAE &&
                data[i + 5] == 0x42 &&
                data[i + 6] == 0x60 &&
                data[i + 7] == 0x82)
            {
                return i + 8; // Return position after IEND
            }
        }

        return data.Length;
    }

    private static Sprite? LoadPngSprite(byte[] data, int offset, int length, int spriteId, string pakName)
    {
        try
        {
            using var stream = new MemoryStream(data, offset, length);
            var bitmap = SKBitmap.Decode(stream);

            if (bitmap == null)
                return null;

            // Calculate offsets by analyzing sprite content
            var (offsetX, offsetY) = CalculateSpriteOffset(spriteId, bitmap.Width, bitmap.Height, bitmap);

            return new Sprite
            {
                Id = spriteId,
                Width = bitmap.Width,
                Height = bitmap.Height,
                OffsetX = offsetX,
                OffsetY = offsetY,
                Bitmap = bitmap,
                SourcePak = pakName,
                HasAlpha = bitmap.AlphaType != SKAlphaType.Opaque
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Calculate sprite offset by analyzing the bitmap content.
    /// Matches the community client approach: center-based anchor with content trimming.
    /// </summary>
    private static (int offsetX, int offsetY) CalculateSpriteOffset(int spriteId, int width, int height, SKBitmap? bitmap = null)
    {
        if (bitmap == null)
        {
            // Fallback: center-based offset
            return (width / 2, height / 2);
        }

        // Find the bounding box of non-transparent content
        int sx = width, sy = height, ex = 0, ey = 0;

        unsafe
        {
            var pixels = bitmap.GetPixels();
            var ptr = (uint*)pixels.ToPointer();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    uint pixel = ptr[y * width + x];
                    byte alpha = (byte)(pixel >> 24);

                    if (alpha > 0) // Non-transparent pixel
                    {
                        if (x < sx) sx = x;
                        if (y < sy) sy = y;
                        if (x > ex) ex = x;
                        if (y > ey) ey = y;
                    }
                }
            }
        }

        // If no content found, use center
        if (ex < sx || ey < sy)
        {
            return (width / 2, height / 2);
        }

        // Calculate offset: anchor at image center, adjusted for content position
        // This matches the community client: xoff = -(xres/2) + sx, yoff = -(yres/2) + sy
        // In our system, we store positive values and SUBTRACT them during rendering
        // So we need: offsetX = (width/2) - sx, offsetY = (height/2) - sy
        // But actually, for rendering at the tile position, we want the content's CENTER
        // to be at the anchor point, not the image center

        // For isometric sprites, the anchor is typically at the BASE of the sprite
        // So we use the horizontal center of content, and the BOTTOM of content for Y
        int contentCenterX = (sx + ex) / 2;
        int contentBottom = ey + 1;

        return (contentCenterX, contentBottom);
    }

    private static int ParseSpriteIdFromFilename(string filename)
    {
        // Pak filenames are like "00012000.pak" which is hex
        var name = Path.GetFileNameWithoutExtension(filename);
        if (int.TryParse(name, System.Globalization.NumberStyles.HexNumber, null, out int id))
            return id;
        return 0;
    }

    public async Task<int> LoadAllPaksAsync(string directory, IProgress<(int loaded, int total, string currentFile)>? progress = null)
    {
        if (!Directory.Exists(directory))
            return 0;

        // Look for both .pak and .zip files
        var pakFiles = Directory.GetFiles(directory, "*.pak").OrderBy(f => f).ToList();
        var zipFiles = Directory.GetFiles(directory, "*.zip")
            .Where(f => Path.GetFileName(f).StartsWith("gx", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f).ToList();

        var allFiles = pakFiles.Concat(zipFiles).ToArray();
        int totalLoaded = 0;

        for (int i = 0; i < allFiles.Length; i++)
        {
            var file = allFiles[i];
            progress?.Report((i, allFiles.Length, Path.GetFileName(file)));

            Dictionary<int, Sprite> sprites;
            if (file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                sprites = await LoadZipAsync(file);
            }
            else
            {
                sprites = await LoadPakAsync(file);
            }
            totalLoaded += sprites.Count;
        }

        progress?.Report((allFiles.Length, allFiles.Length, "Complete"));
        return totalLoaded;
    }

    /// <summary>
    /// Load sprites from a zip file containing PNG images.
    /// Supports the Astonia community client gx*.zip format.
    /// </summary>
    public async Task<Dictionary<int, Sprite>> LoadZipAsync(string filePath)
    {
        var sprites = new Dictionary<int, Sprite>();

        if (!File.Exists(filePath))
            return sprites;

        try
        {
            var zipName = Path.GetFileName(filePath);

            using var archive = ZipFile.OpenRead(filePath);

            foreach (var entry in archive.Entries)
            {
                // Skip directories and non-PNG files
                if (string.IsNullOrEmpty(entry.Name) ||
                    !entry.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Try to extract sprite ID from filename (decimal format like "00012000.png")
                // Note: Must try decimal FIRST since "00012000" parses as hex 0x12000 = 73728
                var name = Path.GetFileNameWithoutExtension(entry.Name);
                int spriteId;

                if (int.TryParse(name, out spriteId))
                {
                    // Decimal filename (primary format for Astonia sprites)
                }
                else if (int.TryParse(name, System.Globalization.NumberStyles.HexNumber, null, out spriteId))
                {
                    // Hex filename (fallback)
                }
                else
                {
                    // Skip files without numeric names
                    continue;
                }

                try
                {
                    using var stream = entry.Open();
                    using var memStream = new MemoryStream();
                    await stream.CopyToAsync(memStream);
                    memStream.Position = 0;

                    var bitmap = SKBitmap.Decode(memStream);
                    if (bitmap != null)
                    {
                        var (offsetX, offsetY) = CalculateSpriteOffset(spriteId, bitmap.Width, bitmap.Height, bitmap);

                        var sprite = new Sprite
                        {
                            Id = spriteId,
                            Width = bitmap.Width,
                            Height = bitmap.Height,
                            OffsetX = offsetX,
                            OffsetY = offsetY,
                            Bitmap = bitmap,
                            SourcePak = zipName,
                            HasAlpha = bitmap.AlphaType != SKAlphaType.Opaque
                        };

                        sprites[spriteId] = sprite;

                        // Add to global cache
                        _sprites[spriteId] = sprite;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading sprite {entry.Name} from {zipName}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading zip {filePath}: {ex.Message}");
        }

        return sprites;
    }

    public Sprite? GetSprite(int spriteId)
    {
        // Try to get the sprite directly
        if (_sprites.TryGetValue(spriteId, out var sprite))
            return sprite;

        // If not found, try mapping to a base sprite (for virtual sprites)
        int baseId = SpriteMapper.GetBaseSprite(spriteId);
        if (baseId != spriteId && _sprites.TryGetValue(baseId, out sprite))
            return sprite;

        return null;
    }

    public bool HasSprite(int spriteId)
    {
        return _sprites.ContainsKey(spriteId);
    }

    public IEnumerable<int> GetLoadedSpriteIds()
    {
        return _sprites.Keys.OrderBy(k => k).ToList();
    }

    public void Clear()
    {
        foreach (var sprite in _sprites.Values)
        {
            sprite.Dispose();
        }
        _sprites.Clear();
    }

    public void Dispose()
    {
        Clear();
    }
}
