using System.Linq;
using System.Text.Json;

using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    public sealed class OmNomSkinManifestTests
    {
        private static OmNomSkinDefinition Parse(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return OmNomSkinRegistry.ParseSkinEntry(document.RootElement);
        }

        [Fact]
        public void AtlasesDefaultToSmoothWhenAbsent()
        {
            Assert.Equal(["char_animations_smooth"], Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml"}""").Atlases);
        }

        [Fact]
        public void AtlasesDefaultToSmoothWhenEmptyOrNotStrings()
        {
            Assert.Equal(["char_animations_smooth"], Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml","atlases":[]}""").Atlases);
            Assert.Equal(["char_animations_smooth"], Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml","atlases":[1," "]}""").Atlases);
        }

        [Fact]
        public void AtlasesAreRead()
        {
            Assert.Equal(["x", "y"], Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml","atlases":["x",2,"y"]}""").Atlases);
        }

        [Fact]
        public void LayersAbsentMeansNull()
        {
            Assert.Null(Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml"}""").Layers);
        }

        [Fact]
        public void LayersAreRead()
        {
            Assert.Equal(
                ["Sprout", "Skin14Pirate"],
                Parse(/*lang=json,strict*/ """{"id":"A","animationXml":"a.xml","layers":["Sprout","Skin14Pirate"]}""").Layers);
        }

        [Fact]
        public void PrehistoricDeclaresItsAtlas()
        {
            Assert.Equal(
                ["char_animations_body_prehistoric"],
                OmNomSkinRegistry.XmlSkins.Single(s => s.Id == "OM_NOM_PREHISTORIC").Atlases);
        }
    }
}
