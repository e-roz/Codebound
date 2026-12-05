using System.Collections.Generic;

namespace Codebound.Core
{
    // One skin tone. Light and Shadow are the two skin colors of the warden sprite, packed as 0xRRGGBB.
    public sealed class SkinInfo
    {
        public int Id { get; }
        public string Label { get; }
        public int Light { get; }
        public int Shadow { get; }

        public SkinInfo(int id, string label, int light, int shadow)
        {
            Id = id;
            Label = label;
            Light = light;
            Shadow = shadow;
        }
    }

    public static class SkinCatalog
    {
        public const int DefaultId = 0;

        static readonly SkinInfo[] _skins =
        {
            // Tone 0 must stay as the colors already painted in warden_look1.png / warden_look2.png.
            new SkinInfo(0, "Original", 0xF7C282, 0xE19A65),

            new SkinInfo(1, "Tan", 0xD9A066, 0xB57A4A),
            new SkinInfo(2, "Brown", 0xA66A3F, 0x80482B),
            new SkinInfo(3, "Dark", 0x6B4226, 0x4A2B18),
            new SkinInfo(4, "Goblin Green", 0x8CC96B, 0x5F9E4A)
        };

        public static IReadOnlyList<SkinInfo> Skins => _skins;

        public static bool IsValid(int id) => id >= 0 && id < _skins.Length;

        public static int Normalize(int id) => IsValid(id) ? id : DefaultId;

        public static SkinInfo Get(int id) => _skins[Normalize(id)];
    }
}
