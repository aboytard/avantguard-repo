using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardWorkflowEngineTests.Stubs;
using NUnit.Framework;
using ToolCalibrationCheckService;
using ToolCalibrationCheckService.CustomException;
using ToolCalibrationCheckServiceTests.Stubs;
using ToolCheckCalibrationCheckServiceTests.Stubs;

namespace ToolCheckCalibrationCheckServiceTests
{
    public class ToolCalibrationCheckServiceTest
    {
        private ToolCalibrationService toolCalibrationService;
        private ToolCheckCalibrationProviderStub toolCheckCalibrationProviderStub;
        private NotificationServiceConsumerStub notificationServiceConsumerStub;
        private Dictionary<ServiceInterfaceDescriptors, TighteningControlConsumer> tighteningConsumerMapping;
        private CommunicationProviderStub communicationProviderStub;
        private AvantguardTighteningControlConsumerStub tighteningControlConsumerStub1;
        private AvantguardTighteningControlConsumerStub tighteningControlConsumerStub2;
        private ToolCalibrationInfos validCalibrationInfos1;
        private string equipmentIndex1;
        private ToolCalibrationInfos validCalibrationInfos2;
        private string equipmentIndex2;


        private Dictionary<ServiceInterfaceDescriptors, IEnumerable<string>> controllerStationsMapping;
        [SetUp]
        public void Setup()
        {
            tighteningControlConsumerStub1 = StubCreator.CreateTighteningConsumerStub();
            tighteningControlConsumerStub2 = StubCreator.CreateTighteningConsumerStub();

            tighteningConsumerMapping = new();

            tighteningConsumerMapping.TryAdd(DuplicateContextHelper.GetDescriptorsForTighteningControl("127.0.0.1_4545"), tighteningControlConsumerStub1);
            tighteningConsumerMapping.TryAdd(DuplicateContextHelper.GetDescriptorsForTighteningControl("127.0.0.1_4546"), tighteningControlConsumerStub2);

            var stationNames = new List<string> { "1_1" };
            controllerStationsMapping = new();
            controllerStationsMapping.TryAdd(DuplicateContextHelper.GetDescriptorsForTighteningControl("127.0.0.1_4545"), stationNames);
            controllerStationsMapping.TryAdd(DuplicateContextHelper.GetDescriptorsForTighteningControl("127.0.0.1_4546"), stationNames);

            toolCheckCalibrationProviderStub = new ToolCheckCalibrationProviderStub();

            communicationProviderStub = new();
            notificationServiceConsumerStub = new();
            toolCalibrationService = new();
            toolCalibrationService.Init(toolCheckCalibrationProviderStub, tighteningConsumerMapping, communicationProviderStub, 
                notificationServiceConsumerStub,
                controllerStationsMapping, 200);

            
            validCalibrationInfos1 = new ToolCalibrationInfos()
            {
                NumberOfTightening = 3,
                Pset="1",
                LooseningInfo = new LooseningInfo()
                {
                    Enabled = false,
                    Pset = "2"
                }
            };
            equipmentIndex1 = "127.0.0.1_4545";

            validCalibrationInfos2 = new ToolCalibrationInfos()
            {
                NumberOfTightening = 3,
                Pset = "1",
                LooseningInfo = new LooseningInfo()
                {
                    Enabled = false,
                    Pset = "2"
                }
            };
            equipmentIndex2 = "127.0.0.1_4546";
        }


        [Test]
        public void NotPushedController_StartCalibration_ShouldReturnException()
        {
            string unpushedEquipmentIndex = "127.0.0.1_4547";
            var invalidCalibrationInfos = new ToolCalibrationInfos()
            {
                NumberOfTightening = 3,
                Pset = "1"
            };
            Assert.ThrowsAsync<NotPushedEquipmentException>(async ()=> await toolCalibrationService.StartCheck(invalidCalibrationInfos, unpushedEquipmentIndex));
        }

        [Test]
        public async Task SeveralParall_CalibrationTest()
        {
            await toolCalibrationService.StartCheck(validCalibrationInfos1, equipmentIndex1);
            await toolCalibrationService.StartCheck(validCalibrationInfos2, equipmentIndex2);

            await SimulateTighteningActions(3, tighteningControlConsumerStub1);
            Assert.IsFalse(toolCalibrationService.CheckIfProcessorStillRunning(equipmentIndex1));
            Assert.IsTrue(toolCalibrationService.CheckIfProcessorStillRunning(equipmentIndex2));

            await SimulateTighteningActions(3, tighteningControlConsumerStub2);
            Assert.IsFalse(toolCalibrationService.CheckIfProcessorStillRunning(equipmentIndex1));
        }

        [Test]
        public async Task RestartOnGoingCalibration_ShouldThrowAnException()
        {
            await toolCalibrationService.StartCheck(validCalibrationInfos1, equipmentIndex1);
            Assert.ThrowsAsync<AlreadyStartedCalibrationException>(async () =>
            { await toolCalibrationService.StartCheck(validCalibrationInfos1, equipmentIndex1); });
        }

        [Test]
        public async Task SeveralCalibrationInARowTest()
        {
            for (int i = 0; i < 5; i++)
            {
                await toolCalibrationService.StartCheck(validCalibrationInfos1, equipmentIndex1);
                Assert.IsTrue(toolCalibrationService.CheckIfProcessorStillRunning(equipmentIndex1));

                await SimulateTighteningActions(3, tighteningControlConsumerStub1);
                Assert.IsFalse(toolCalibrationService.CheckIfProcessorStillRunning(equipmentIndex1));
            }
        }

        [Test]
        public async Task GetStatusTest()
        {
            await toolCalibrationService.StartCheck(validCalibrationInfos1, equipmentIndex1);
            Assert.IsTrue(toolCalibrationService.GetCalibrationStatus(equipmentIndex1));
            await toolCalibrationService.StopCheck(equipmentIndex1);
            Assert.IsFalse(toolCalibrationService.GetCalibrationStatus(equipmentIndex1));
        }

        private async Task SimulateTighteningActions(int number, AvantguardTighteningControlConsumerStub tighteningStub)
        {
            for (int i = 0; i < number; i++)
            {
                await Task.Delay(50);
                await tighteningStub.FakeTighteningActionCompletedAsync(1, ActionCompletedStatusEnum.Ok);
            }
        }

        [TearDown]
        public void Cleanup()
        {
            toolCalibrationService.Dispose();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}