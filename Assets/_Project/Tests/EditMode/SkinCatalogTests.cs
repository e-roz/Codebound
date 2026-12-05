using System.IO;
using System.Linq;
using Codebound.App;
using Codebound.Core;
using NUnit.Framework;
using UnityEngine;

namespace Codebound.Tests
{
    public class SkinCatalogTests
    {
        // The skin colors painted into warden_look1.png and warden_look2.png.
        const int OriginalLight = 0xF7C282;
        const int OriginalShadow = 0xE19A65;

        [Test]
        public void HasFiveTones()
        {
            Assert.AreEqual(5, SkinCatalog.Skins.Count);
        }

        [Test]
        public void Ids_MatchTheirPosition()
        {
            for (var i = 0; i < SkinCatalog.Skins.Count; i++)
                Assert.AreEqual(i, SkinCatalog.Skins[i].Id);
        }

        [Test]
        public void DefaultTone_IsTheOriginalSpriteSkin()
        {
            var original = SkinCatalog.Skins[SkinCatalog.DefaultId];
            Assert.AreEqual(OriginalLight, original.Light);
            Assert.AreEqual(OriginalShadow, original.Shadow);
        }

        [TestCase(0, true)]
        [TestCase(-1, false)]
        [TestCase(99, false)]
        public void IsValid_OnlyForExistingIds(int id, bool expected)
        {
            Assert.AreEqual(expected, SkinCatalog.IsValid(id));
        }

        [TestCase(-5)]
        [TestCase(99)]
        public void Normalize_FallsBackToDefault_ForUnknownIds(int id)
        {
            Assert.AreEqual(SkinCatalog.DefaultId, SkinCatalog.Normalize(id));
        }

        [Test]
        public void Labels_AreNotEmpty_AndUnique()
        {
            var labels = SkinCatalog.Skins.Select(s => s.Label).ToList();
            Assert.IsTrue(labels.All(l => !string.IsNullOrWhiteSpace(l)));
            Assert.AreEqual(labels.Count, labels.Distinct().Count());
        }

        [Test]
        public void EachTone_HasADifferentShadowThanLight_AndNoToneRepeats()
        {
            Assert.IsTrue(SkinCatalog.Skins.All(s => s.Light != s.Shadow));
            Assert.AreEqual(SkinCatalog.Skins.Count, SkinCatalog.Skins.Select(s => s.Light).Distinct().Count());
        }
    }

    public class SkinSaveTests
    {
        string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "codebound-skin-" + System.Guid.NewGuid());
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_directory, true);

        [Test]
        public void NewSave_UsesTheDefaultSkin()
        {
            Assert.AreEqual(SkinCatalog.DefaultId, new PlayerSave().skinId);
        }

        [Test]
        public void SkinChoice_SurvivesSaveAndLoad()
        {
            var service = new SaveService(_directory);
            service.Save(new PlayerSave { playerName = "Jean", lookId = 1, skinId = 3 });

            Assert.IsTrue(service.TryLoad(out var loaded));
            Assert.AreEqual(3, loaded.skinId);
            Assert.AreEqual(1, loaded.lookId);
        }

        [Test]
        public void OldSaveWithoutSkin_LoadsAsTheDefaultSkin()
        {
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{\"version\":1,\"playerName\":\"Jean\",\"lookId\":1}");

            Assert.IsTrue(new SaveService(_directory).TryLoad(out var loaded));
            Assert.AreEqual(SkinCatalog.DefaultId, loaded.skinId);
        }
    }

    public class SpriteRecolorTests
    {
        [Test]
        public void Swaps_OnlyTheSkinColors_AndKeepsEverythingElse()
        {
            var hair = new Color32(0x3F, 0x26, 0x31, 255);
            var source = new[]
            {
                new Color32(0xF7, 0xC2, 0x82, 255), // skin light
                new Color32(0xE1, 0x9A, 0x65, 255), // skin shadow
                hair,
                new Color32(0, 0, 0, 0)             // transparent
            };

            var result = Codebound.UI.SpriteRecolor.Swap(source, SkinCatalog.Skins[SkinCatalog.DefaultId],
                new SkinInfo(9, "Test", 0x112233, 0x445566));

            Assert.AreEqual(new Color32(0x11, 0x22, 0x33, 255), result[0]);
            Assert.AreEqual(new Color32(0x44, 0x55, 0x66, 255), result[1]);
            Assert.AreEqual(hair, result[2]);
            Assert.AreEqual(0, result[3].a);
        }
    }
}
