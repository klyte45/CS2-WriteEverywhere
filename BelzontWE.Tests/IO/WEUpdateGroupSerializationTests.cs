using BelzontWE.Utils;
using NUnit.Framework;
using System.IO;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace BelzontWE.Tests.IO
{
    [TestFixture]
    public class WEUpdateGroupSerializationTests
    {
        [Test]
        public void ToXmlHex_FormatsEightDigitsWithPrefix()
        {
            Assert.AreEqual("0x00000000", WEUpdateGroupIdFormatting.ToXmlHex(0));
            Assert.AreEqual("0xA1B2C3D4", WEUpdateGroupIdFormatting.ToXmlHex(0xA1B2C3D4));
        }

        [Test]
        public void TryParse_AcceptsPrefixedBareAndShortHex()
        {
            Assert.IsTrue(WEUpdateGroupIdFormatting.TryParse("0x00000000", out var zero));
            Assert.AreEqual(0u, zero);
            Assert.IsTrue(WEUpdateGroupIdFormatting.TryParse("A1B2C3D4", out var full));
            Assert.AreEqual(0xA1B2C3D4u, full);
            Assert.IsTrue(WEUpdateGroupIdFormatting.TryParse("ff", out var shortHex));
            Assert.AreEqual(0xFFu, shortHex);
            Assert.IsFalse(WEUpdateGroupIdFormatting.TryParse("not-hex", out _));
        }

        [Test]
        public void ParseMany_DedupesAndSkipsInvalid()
        {
            var ids = WEUpdateGroupIdFormatting.ParseMany(new[] { "0x00000000", "1", "0x00000001", "zzz", "1" });
            Assert.AreEqual(2, ids.Length);
            Assert.AreEqual(0u, ids[0]);
            Assert.AreEqual(1u, ids[1]);
        }

        [Test]
        public void XmlTree_EmptyUpdateGroup_OmitsElements()
        {
            var tree = new WETextDataXmlTree
            {
                self = new WETextDataXml { itemName = "EmptyGroups" },
                updateGroup = System.Array.Empty<string>()
            };
            Assert.IsFalse(tree.ShouldSerializeupdateGroup());
            var xml = tree.ToXML(pretty: false);
            Assert.IsFalse(xml.Contains("<updateGroup"));
        }

        [Test]
        public void XmlTree_UpdateGroup_RoundTripIncludingZero()
        {
            var tree = new WETextDataXmlTree
            {
                self = new WETextDataXml { itemName = "WithGroups" },
                updateGroup = new[] { "0x00000000", "0xA1B2C3D4" }
            };
            var xml = tree.ToXML();
            Assert.IsTrue(xml.Contains("<updateGroup>0x00000000</updateGroup>"));
            Assert.IsTrue(xml.Contains("<updateGroup>0xA1B2C3D4</updateGroup>"));

            var roundTrip = WETextDataXmlTree.FromXML(xml);
            Assert.IsNotNull(roundTrip);
            Assert.AreEqual(2, roundTrip.updateGroup.Length);
            Assert.AreEqual("0x00000000", roundTrip.updateGroup[0]);
            Assert.AreEqual("0xA1B2C3D4", roundTrip.updateGroup[1]);
        }

        [Test]
        public void TransformXml_PropagateFormulaeFrozen_DefaultsFalseAndOmitsWhenFalse()
        {
            var transform = new WETextDataXml.TransformXml();
            Assert.IsFalse(transform.propagateFormulaeFrozen);

            var serializer = new XmlSerializer(typeof(WETextDataXml.TransformXml));
            var sw = new StringWriter();
            serializer.Serialize(sw, transform);
            var doc = XDocument.Parse(sw.ToString());
            Assert.IsNull(doc.Root.Attribute("propagateFormulaeFrozen"));

            transform.propagateFormulaeFrozen = true;
            sw = new StringWriter();
            serializer.Serialize(sw, transform);
            doc = XDocument.Parse(sw.ToString());
            Assert.AreEqual("true", doc.Root.Attribute("propagateFormulaeFrozen")?.Value);

            var missingAttrXml = "<TransformXml />";
            var loaded = (WETextDataXml.TransformXml)serializer.Deserialize(new StringReader(missingAttrXml));
            Assert.IsFalse(loaded.propagateFormulaeFrozen);
        }

        [Test]
        public void XmlExtensions_PropagateFormulaeFrozen_RoundTrip()
        {
            var component = new WETextDataTransform
            {
                propagateFormulaeFrozen = true,
                scaleFormulae = new WETextDataValueFloat3 { defaultValue = UnityEngine.Vector3.one }
            };
            var xml = component.ToXml();
            Assert.IsTrue(xml.propagateFormulaeFrozen);
            var back = xml.ToComponent();
            Assert.IsTrue(back.propagateFormulaeFrozen);

            Assert.IsFalse(((WETextDataXml.TransformXml)null).ToComponent().propagateFormulaeFrozen);
            Assert.IsFalse(new WETextDataXml.TransformXml().ToComponent().propagateFormulaeFrozen);
        }
    }
}
