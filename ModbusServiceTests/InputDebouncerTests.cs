using ModbusService.Utils;
using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace ModbusServiceTests
{
    public class InputDebouncerTests
    {
        [Test]
        public void Test1()
        {
            var hasBeenSet = false;
            var debouncer = new InputDebouncer(TimeSpan.FromHours(1), _ => hasBeenSet = true);
            debouncer.Debounce(true);
            //Should be set immediately, because recently no other state changes:
            Assert.IsTrue(hasBeenSet);
        }

        [Test]
        public void Test2()
        {
            bool? currentState = null;
            var debouncer = new InputDebouncer(TimeSpan.FromHours(1), state => currentState = state);
            debouncer.Debounce(true);
            Assert.IsTrue(currentState.HasValue);
            Assert.IsTrue(currentState.Value);
            debouncer.Debounce(false);
            //Check that state is still set to "true" (because debouncer set to one hour):
            Assert.IsTrue(currentState.Value);
        }

        [Test]
        public async Task Test3()
        {
            bool? currentState = null;
            var debouncer = new InputDebouncer(TimeSpan.FromSeconds(1), state => currentState = state);
            _ = debouncer.Debounce(true);
            Assert.IsTrue(currentState.HasValue);
            Assert.IsTrue(currentState.Value);
            _ = debouncer.Debounce(false);
            Assert.IsTrue(currentState.Value);  //Should still be set to false, because of debounce

            //Wait for debounce end:
            await Task.Delay(TimeSpan.FromSeconds(2));

            //Check that state is set to "false" now (because debouncer set to one second, and we waited longer):
            Assert.IsFalse(currentState.Value);
        }

        [Test]
        public async Task Test4()
        {
            var hasBeenSet = false;
            var debouncer = new InputDebouncer(TimeSpan.FromSeconds(1), _ => hasBeenSet = true);
            _ = debouncer.Debounce(true);
            //Should be set immediately, because recently no other state changes:
            Assert.IsTrue(hasBeenSet);

            //Wait for debounce end:
            await Task.Delay(TimeSpan.FromSeconds(2));

            hasBeenSet = false;
            _ = debouncer.Debounce(false);
            //Should also be set immediately, because last state change more than one second ago:
            Assert.IsTrue(hasBeenSet);
        }

        [Test]
        public async Task Test5()
        {
            int stateChanges = 0;
            bool? currentState = null;
            var debouncer = new InputDebouncer(TimeSpan.FromSeconds(1), state => { stateChanges++; currentState = state; });
            _ = debouncer.Debounce(true);
            Assert.IsTrue(currentState);
            Assert.AreEqual(1, stateChanges);
            //Set to false and immediately to true again:
            _ = debouncer.Debounce(false);
            _ = debouncer.Debounce(true);

            //Wait for debounce end:
            await Task.Delay(TimeSpan.FromSeconds(2));

            //Check that only one further state change occured (because debouncer ignored the "false" in between):
            Assert.AreEqual(2, stateChanges);
            Assert.IsTrue(currentState);
        }
    }
}
