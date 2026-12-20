using System.IO;
using System.Xml.Serialization;
using BelzontWE;
using BelzontWE.Utils;
using NUnit.Framework;
using Unity.Mathematics;

namespace BelzontWE.Tests.IO
{
    [TestFixture]
    public class TransformXmlLegacyScaleTests
    {
        private static readonly XmlSerializer Serializer = new(typeof(WETextDataXml.TransformXml));

        [Test]
        public void XmlDeserializer_LegacyVector3ScaleAttributes_PreserveValues()
        {
            const string xml = """
                <TransformXml>
                  <scale x="2" y="0.5" z="-1" />
                </TransformXml>
                """;
            var loaded = (WETextDataXml.TransformXml)Serializer.Deserialize(new StringReader(xml));
            var transform = loaded.ToComponent();
            Assert.AreEqual(new float3(2f, 0.5f, -1f), transform.scaleFormulae.defaultValue);
        }

        [Test]
        public void XmlDeserializer_FormulaeFloat3Shape_PreserveValues()
        {
            const string xml = """
                <TransformXml>
                  <scale formulae="1+1">
                    <defaultValue x="3" y="4" z="5" />
                  </scale>
                </TransformXml>
                """;
            var loaded = (WETextDataXml.TransformXml)Serializer.Deserialize(new StringReader(xml));
            var transform = loaded.ToComponent();
            Assert.AreEqual(new float3(3f, 4f, 5f), transform.scaleFormulae.defaultValue);
            Assert.AreEqual("1+1", transform.scaleFormulae.Formulae);
        }

        [Test]
        public void XmlRoundTrip_NewFormat_KeepsScale()
        {
            var component = new WETextDataTransform
            {
                scaleFormulae = new WETextDataValueFloat3
                {
                    defaultValue = new float3(1.2f, 3.4f, -0.5f),
                    Formulae = "vars.h",
                },
            };
            var xml = component.ToXml();
            using var sw = new StringWriter();
            Serializer.Serialize(sw, xml);
            var loaded = (WETextDataXml.TransformXml)Serializer.Deserialize(new StringReader(sw.ToString()));
            var back = loaded.ToComponent();
            Assert.AreEqual(component.scaleFormulae.defaultValue, back.scaleFormulae.defaultValue);
            Assert.AreEqual(component.scaleFormulae.Formulae, back.scaleFormulae.Formulae);
        }
    }
}