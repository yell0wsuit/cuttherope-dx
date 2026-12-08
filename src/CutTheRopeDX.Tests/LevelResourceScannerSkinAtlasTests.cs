using System.Linq;
using System.Xml.Linq;

using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards that a target warms the atlases its skin's animation draws from, as the skin manifest lists them.
    /// </summary>
    public class LevelResourceScannerSkinAtlasTests
    {
        /// <summary>Picker slot of an XML skin: slot 0 is the classic Om Nom.</summary>
        private static int SlotOf(string id)
        {
            int index = OmNomSkinRegistry.XmlSkins.ToList().FindIndex(s => s.Id == id);
            Assert.True(index >= 0, id);
            return index + 1;
        }

        /// <summary>Scans a level with one target whose <c>targetType</c> forces the given slot.</summary>
        private static string[] ScanTarget(int slot)
        {
            return LevelResourceScanner.GetRequiredResources(
                XElement.Parse($"<map><gameDesign><target targetType=\"{slot + 1}\" /></gameDesign></map>"), 0);
        }

        [Fact]
        public void PrehistoricTargetLoadsPrehistoricAtlasNotSmooth()
        {
            string[] resources = ScanTarget(SlotOf("OM_NOM_PREHISTORIC"));

            Assert.Contains("char_animations_body_prehistoric", resources);
            Assert.DoesNotContain("char_animations_smooth", resources);
        }

        [Fact]
        public void PirateTargetLoadsSmooth()
        {
            Assert.Contains("char_animations_smooth", ScanTarget(SlotOf("OM_NOM_PIRATE")));
        }
    }
}
