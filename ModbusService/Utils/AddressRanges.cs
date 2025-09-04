using System.Collections.Generic;
using System.Linq;

namespace ModbusService.Utils
{
    public static class AddressRanges
    {
        /// <summary>
        /// The size of a range of subsequent irrelevant addresses which are tolerated.
        /// </summary>
        private const int EMPTY_RANGE_TOLERANCE = 10;

        /// <summary>
        /// Returns address ranges to perform a multi read on in order to receive all input addresses.
        /// Strives to minimize the amount of ranges while at the same times tries to avoid huge ranges of
        /// irrelevant inputs (controlled by constant EMPTY_RANGE_TOLERANCE).
        /// Example: Input addresses 0, 3, 6, 40, 42 return two ranges (0,..) and (40,..)
        /// </summary>
        public static IEnumerable<(ushort startAddress, ushort amount)> GetInputAddressRanges(IEnumerable<ushort> addresses)
        {
            if (!addresses.Any())
            {
                yield break;
            }

            var sortedAddresses = addresses.OrderBy(address => address).ToList();
            ushort? startAddress = null;
            foreach (var (address, difference) in sortedAddresses.Zip(sortedAddresses.Skip(1), 
                (a1, a2) => (address: a1, difference: a2 - a1)))
            {
                if (!startAddress.HasValue)
                {
                    startAddress = address;
                }

                if (difference > EMPTY_RANGE_TOLERANCE)
                {
                    yield return (startAddress.Value, (ushort)(address - startAddress.Value + 1));
                    startAddress = null;
                }
            }

            var lastAddress = sortedAddresses.Last();
            if (!startAddress.HasValue)
            {
                startAddress = lastAddress;
            }
            yield return (startAddress.Value, (ushort)(lastAddress - startAddress.Value + 1));
        }
    }
}
