using ModbusService.Utils;
using NUnit.Framework;
using System.Linq;

namespace ModbusServiceTests
{
    public class AddressRangesTests
    {
        [Test]
        public void Test1()
        {
            var addresses = new ushort[] { 0, 1, 2, 3, 4, 6, 9, 35, 41, 44, 50 };
            var ranges = AddressRanges.GetInputAddressRanges(addresses).ToList();
            Assert.AreEqual(2, ranges.Count);
            Assert.AreEqual((0, 10), ranges[0]);
            Assert.AreEqual((35, 16), ranges[1]);
        }

        [Test]
        public void Test2()
        {
            var addresses = new ushort[] { 0, 35, 36, 50 };
            var ranges = AddressRanges.GetInputAddressRanges(addresses).ToList();
            Assert.AreEqual(3, ranges.Count);
            Assert.AreEqual((0, 1), ranges[0]);
            Assert.AreEqual((35, 2), ranges[1]);
            Assert.AreEqual((50, 1), ranges[2]);
        }
    }
}