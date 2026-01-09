namespace Astonia3.Editor.Core.Services.Sprites;

/// <summary>
/// Maps virtual sprite IDs to their base sprite IDs.
/// Many sprites in Astonia 3 are "virtual" - they don't exist as actual images
/// but are dynamically generated from other sprites with color/lighting transforms.
/// This mapper allows the editor to display the base sprite as a fallback.
/// Mappings derived from Astonia_3_Client/moac/sprite.c
/// </summary>
public static class SpriteMapper
{
    /// <summary>
    /// Get the base sprite ID for a virtual sprite.
    /// Returns the original ID if no mapping exists.
    /// </summary>
    public static int GetBaseSprite(int spriteId)
    {
        // === 59xxx Virtual Sprites (from sprite.c) ===

        // Edemon loader ground sprites (59021-59028 -> 14241+offset)
        if (spriteId >= 59021 && spriteId <= 59028)
            return 14241 + (spriteId - 59021);

        // Edemon loader ground animated (59029 -> 14248)
        if (spriteId == 59029)
            return 14248;

        // Edemon loader platform red (59030-59033 -> 14257)
        if (spriteId >= 59030 && spriteId <= 59033)
            return 14257;

        // Edemon loader platform (59034-59039 -> 14257+offset)
        if (spriteId >= 59034 && spriteId <= 59039)
            return 14257 + (spriteId - 59034);

        // Edemon loader platform scaled (59040-59043 -> 14256)
        if (spriteId >= 59040 && spriteId <= 59043)
            return 14256;

        // Palisade (59044-59053 -> 20909+offset)
        if (spriteId >= 59044 && spriteId <= 59053)
            return 20909 + (spriteId - 59044);

        // Krugs (59054-59067 -> 21302+offset)
        if (spriteId >= 59054 && spriteId <= 59067)
            return 21302 + (spriteId - 59054);

        // Krugs variant (59068-59081 -> 21302+offset)
        if (spriteId >= 59068 && spriteId <= 59081)
            return 21302 + (spriteId - 59068);

        // Weapons decoration (59082-59085 -> 21252+offset)
        if (spriteId >= 59082 && spriteId <= 59085)
            return 21252 + (spriteId - 59082);

        // Shields decoration (59086-59093 -> 21256+offset)
        if (spriteId >= 59086 && spriteId <= 59093)
            return 21256 + (spriteId - 59086);

        // Rich table/chair (59094-59099 -> 21209+offset)
        if (spriteId >= 59094 && spriteId <= 59099)
            return 21209 + (spriteId - 59094);

        // Rich table/chair variant (59100-59105 -> 21209+offset)
        if (spriteId >= 59100 && spriteId <= 59105)
            return 21209 + (spriteId - 59100);

        // Rich chair (59106-59107 -> 21209+offset)
        if (spriteId >= 59106 && spriteId <= 59107)
            return 21209 + (spriteId - 59106);

        // Floor tiles (59108-59116 -> 12090+offset)
        if (spriteId >= 59108 && spriteId <= 59116)
            return 12090 + (spriteId - 59108);

        // Floor tiles variant (59117-59120 -> 12110+offset)
        if (spriteId >= 59117 && spriteId <= 59120)
            return 12110 + (spriteId - 59117);

        // Wall tiles dark (59121-59129 -> 20318+offset)
        if (spriteId >= 59121 && spriteId <= 59129)
            return 20318 + (spriteId - 59121);

        // Wall tiles darker (59130-59138 -> 20309+offset) - IMPORTANT: building walls
        if (spriteId >= 59130 && spriteId <= 59138)
            return 20309 + (spriteId - 59130);

        // Furniture (59139-59140 -> 21269+offset)
        if (spriteId >= 59139 && spriteId <= 59140)
            return 21269 + (spriteId - 59139);

        // Furniture variant (59141-59142 -> 21309+offset)
        if (spriteId >= 59141 && spriteId <= 59142)
            return 21309 + (spriteId - 59141);

        // Tables (59143-59144 -> 21240+offset)
        if (spriteId >= 59143 && spriteId <= 59144)
            return 21240 + (spriteId - 59143);

        // Furniture green (59145-59150 -> 21209+offset)
        if (spriteId >= 59145 && spriteId <= 59150)
            return 21209 + (spriteId - 59145);

        // Weapons decoration scaled (59151-59154 -> 21252+offset)
        if (spriteId >= 59151 && spriteId <= 59154)
            return 21252 + (spriteId - 59151);

        // Interior objects (59155-59162 -> 14030+offset)
        if (spriteId >= 59155 && spriteId <= 59162)
            return 14030 + (spriteId - 59155);

        // Interior objects variant (59163-59170 -> 14060+offset)
        if (spriteId >= 59163 && spriteId <= 59170)
            return 14060 + (spriteId - 59163);

        // Interior large (59171-59192 -> 14090+offset)
        if (spriteId >= 59171 && spriteId <= 59192)
            return 14090 + (spriteId - 59171);

        // Single mappings
        if (spriteId == 59193) return 14092;
        if (spriteId == 59194) return 0; // Nothing
        if (spriteId == 59195) return 51085;

        // Animated tiles (59196-59199 -> 51110)
        if (spriteId >= 59196 && spriteId <= 59199)
            return 51110;

        // Ground tiles colored (59200-59239 -> 10120+offset)
        if (spriteId >= 59200 && spriteId <= 59239)
            return 10120 + (spriteId - 59200);

        // Ground tiles colored variant (59240-59249 -> 10190+offset)
        if (spriteId >= 59240 && spriteId <= 59249)
            return 10190 + (spriteId - 59240);

        // === Existing mappings below ===

        // Moors ground tiles (59744-59761 -> 20797+offset)
        if (spriteId >= 59744 && spriteId <= 59761)
            return 20797 + (spriteId - 59744);

        // Shrike stones (59762-59770 -> 21780+offset)
        if (spriteId >= 59762 && spriteId <= 59770)
            return 21780 + (spriteId - 59762);

        // Blue wall torches and variants (59698-59737 -> various base sprites)
        if (spriteId >= 59698 && spriteId <= 59701)
            return 17000 + (spriteId - 59698);
        if (spriteId >= 59702 && spriteId <= 59705)
            return 17032 + (spriteId - 59702);
        if (spriteId >= 59706 && spriteId <= 59709)
            return 51104 + (spriteId - 59706);
        if (spriteId >= 59710 && spriteId <= 59713)
            return 17000 + (spriteId - 59710);
        if (spriteId >= 59714 && spriteId <= 59717)
            return 17032 + (spriteId - 59714);
        if (spriteId >= 59718 && spriteId <= 59721)
            return 51104 + (spriteId - 59718);
        if (spriteId >= 59722 && spriteId <= 59725)
            return 17000 + (spriteId - 59722);
        if (spriteId >= 59726 && spriteId <= 59729)
            return 17032 + (spriteId - 59726);

        // Blue torch variants (59730-59737 -> 20044/20054/20064/20074)
        if (spriteId == 59730 || spriteId == 59734) return 20044;
        if (spriteId == 59731 || spriteId == 59735) return 20054;
        if (spriteId == 59732 || spriteId == 59736) return 20064;
        if (spriteId == 59733 || spriteId == 59737) return 20074;

        // Other special mappings
        if (spriteId == 59738) return 51118;
        if (spriteId >= 59739 && spriteId <= 59742)
            return 17048 + (spriteId - 59739);
        if (spriteId == 59743) return 14200;
        if (spriteId == 59771) return 10318;
        if (spriteId == 59772) return 50337;

        // 59790-59793 -> sprite+4 (animated)
        if (spriteId >= 59790 && spriteId <= 59793)
            return spriteId + 4;

        // White berries (60000-60014 -> 11020+offset)
        if (spriteId >= 60000 && spriteId <= 60014)
            return 11020 + (spriteId - 60000);

        // Northern land wallset (60015-60021)
        if (spriteId >= 60015 && spriteId <= 60021)
            return 15400 + (spriteId - 60015);

        // Creeper variants (56700-56799 range) - map to base creeper sprites
        if (spriteId >= 56700 && spriteId < 56800)
        {
            // These are typically color variants of sprites in the 50000-51000 range
            int offset = spriteId - 56700;
            return 50700 + (offset % 100);
        }

        // General fallback for 56xxx range - try mapping to 50xxx
        if (spriteId >= 56000 && spriteId < 57000)
        {
            return spriteId - 6000; // 56xxx -> 50xxx
        }

        // No mapping - return original
        return spriteId;
    }

    /// <summary>
    /// Check if a sprite ID is a virtual sprite (needs mapping)
    /// </summary>
    public static bool IsVirtualSprite(int spriteId)
    {
        return GetBaseSprite(spriteId) != spriteId;
    }
}
