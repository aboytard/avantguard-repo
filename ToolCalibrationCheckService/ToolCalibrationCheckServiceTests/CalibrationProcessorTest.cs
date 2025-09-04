using AMPServiceLib.Setup.SharedData;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using NUnit.Framework;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCalibrationCheckServiceTests.Stubs;

namespace ToolCalibrationCheckServiceTests
{
    public class CalibrationProcessorTest
    {
        private CalibrationProcessorStub calibrationProcessor;
        private ToolCalibrationInfos calibrationInfos;

        [SetUp]
        public void Setup()
        {
            string equipmentIndex = "127.0.0.1_4545";
            calibrationInfos = new ToolCalibrationInfos()
            {
                NumberOfTightening = 3,
                Pset = "1",
                LooseningInfo = new LooseningInfo()
                {
                    Enabled = false,
                    Pset = "2"
                }
            };
            var stationNames = new List<string> { "1_1" };

            calibrationProcessor = StubCreator.CreateCalibrationProcessorStub(calibrationInfos, equipmentIndex, stationNames);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task StartCalibration_ShouldRun_WithoutException(bool stationHoldingTool)
        {
            await calibrationProcessor.PerformCalibrationStub(stationHoldingTool);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);

            await Task.Delay(50);
            await SimulateTighteningActions(1);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);
            await SimulateTighteningActions(1);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);
            await SimulateTighteningActions(1);
            Assert.IsTrue(calibrationProcessor.IsCalibrationFinished);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task NewTighteningResult_ShouldNotFinishTheCalibration(bool stationHoldingTool)
        {
            await calibrationProcessor.PerformCalibrationStub(stationHoldingTool);
            var fakeResult = new TighteningResult()
            {
                InternalResultId = 0,
                OverallStatus = TighteningResultStatusEnum.Ok,
                TighteningProgramId = calibrationInfos.Pset,
                TighteningSequenceId = "1",
                ResultIdentifiers = new List<string>() { "Tool-Calibration" },
                SpindleTighteningResults = new List<SpindleTighteningResult>()
                {
                    new SpindleTighteningResult()
                    {
                        SpindleStatus = TighteningResultStatusEnum.Ok,
                        Angle = 5,
                        Torque = 4,
                    }
                }
            };
            await calibrationProcessor.TighteningControlConsumerStub.FakeNewTighteningResultAsync(1,0, fakeResult);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task StopCalibration_ShouldKillTheProcessor(bool stationHoldingTool)
        {
            await calibrationProcessor.PerformCalibrationStub(stationHoldingTool);
            await calibrationProcessor.StopCheck(calibrationProcessor.CalibrationTighteningActionId);
            Assert.IsTrue(calibrationProcessor.IsCalibrationFinished);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CalibrationWithLoosening(bool stationHoldingTool)
        {
            var newLooseningInfo = new LooseningInfo()
            {
                Enabled = true,
                Pset = "2"
            };
            calibrationInfos.LooseningInfo= newLooseningInfo;
            await calibrationProcessor.PerformCalibrationStub(stationHoldingTool);

            await SimulateTighteningActions(3);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);

            await SimulateTighteningActions(2);
            Assert.IsFalse(calibrationProcessor.IsCalibrationFinished);

            await SimulateTighteningActions(1);
            Assert.IsTrue(calibrationProcessor.IsCalibrationFinished);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task ControlAvailabilityChangedEvent_ShouldStopTheProcessor(bool stationHoldingTool)
        {
            var newLooseningInfo = new LooseningInfo()
            {
                Enabled = true,
                Pset = "2"
            };
            calibrationInfos.LooseningInfo = newLooseningInfo;
            await calibrationProcessor.PerformCalibrationStub(stationHoldingTool);
            await SimulateTighteningActions(1);
            await calibrationProcessor.TighteningControlConsumerStub.FakeControlAvailabilityChanged(false,new TighteningControllerInfos());
            Assert.IsTrue(calibrationProcessor.IsCalibrationFinished);
        }

        private async Task SimulateTighteningActions(int number)
        {
            for (int i = 0; i < number; i++)
            {
                await Task.Delay(50);
                await calibrationProcessor.TighteningControlConsumerStub.FakeTighteningActionCompletedAsync(1, ActionCompletedStatusEnum.Ok);
            }
        }

        [TearDown]
        public void Cleanup()
        {
            if(!calibrationProcessor.IsCalibrationFinished)
                calibrationProcessor.Dispose();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}
