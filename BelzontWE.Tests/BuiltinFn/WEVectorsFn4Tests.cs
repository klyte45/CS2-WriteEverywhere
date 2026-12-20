using BelzontWE.Builtin;
using NUnit.Framework;
using Unity.Mathematics;

namespace BelzontWE.Tests.BuiltinFn
{
    [TestFixture]
    public class WEVectorsFn4Tests
    {
        [Test]
        public void Converters_RoundTripUShort4()
        {
            var src = new ushort4(1, 2, 3, 4);
            var asInt = WEVectorsFn.ToInt4(src);
            Assert.AreEqual(new int4(1, 2, 3, 4), asInt);
            var asFloat = WEVectorsFn.ToFloat4(src);
            var back = WEVectorsFn.ToUShort4(asFloat);
            Assert.AreEqual(src, back);
        }

        [Test]
        public void Converters_ChainFloat4Int4UShort4()
        {
            var floats = WEVectorsFn.ToFloat4(10f, 20f, 30f, 40f);
            var ints = WEVectorsFn.ToInt4(floats);
            var shorts = WEVectorsFn.ToUShort4(ints);
            Assert.AreEqual(new ushort4(10, 20, 30, 40), shorts);
            Assert.AreEqual(floats, WEVectorsFn.ToFloat4(shorts));
        }

        [Test]
        public void ToUShort4_ClampsOutOfRange()
        {
            var v = WEVectorsFn.ToUShort4(new float4(-3f, 1.6f, 70000f, 10f));
            Assert.AreEqual(0, v.x);
            Assert.AreEqual(2, v.y);
            Assert.AreEqual(ushort.MaxValue, v.z);
            Assert.AreEqual(10, v.w);
        }
    }
}
