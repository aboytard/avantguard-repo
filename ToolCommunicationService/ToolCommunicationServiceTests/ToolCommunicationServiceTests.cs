using AMPServiceLib.Setup.SharedData;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using NUnit.Framework;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.DataTypes;
using ToolCommunicationServiceTests.TestClasses;

namespace ToolCommunicationServiceTests
{
    public class ToolCommunicationServiceTests
    {
        TestStorageService firmwareStorageService;
        [SetUp]
        public void Setup()
        {
            firmwareStorageService = new TestStorageService();
            firmwareStorageService.Init("", "TestConfig\\TestConfiguration.json");
        }

        [Test]
        public void TestFirmwareVersion()
        {
            ControllerVersionItem a = new ControllerVersionItem()
            {
                Enabled = true,
                Version = "12.34.56",
                ValidType = ValidTypeEnum.Valid,
                CheckPartialString = true
            };
            Assert.IsTrue(a.CheckControllerFirmwareVersion("werr12.34.56_dtere"), "TestFirmwareVersion werr12.34.56_dtere");
            Assert.IsTrue(a.CheckControllerFirmwareVersion("12.34.56"), "TestFirmwareVersion 12.34.56");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr13.34.56_dtere"), "TestFirmwareVersion not werr13.34.56_dtere");
        }

        [Test]
        public void TestFirmwareVersionDotNumber()
        {
            var str = TestControllerVersionItem.TestGetDotNumber("werr13.34.56_dtere");
            Assert.IsTrue(str == "13.34.56", "TestFirmwareVersionDotNumber werr12.34.56_dtere");
        }

        [Test]
        public void TestFirmareWildCards()
        {
            ControllerVersionItem a = new ControllerVersionItem()
            {
                Enabled = true,
                Version = "12.34.*",
                ValidType = ValidTypeEnum.Valid,
                CheckPartialString = true
            };

            Assert.IsTrue(a.CheckControllerFirmwareVersion("werr12.34.56_dtere"), "TestFirmareWildCards werr12.34.56_dtere");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr13.34.56_dtere"), "TestFirmareWildCards not werr13.34.56_dtere");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr12.3.56_dtere"), "TestFirmareWildCards not werr12.3.56_dtere");

            a = new ControllerVersionItem()
            {
                Enabled = true,
                Version = "*.34.*",
                ValidType = ValidTypeEnum.Valid,
                CheckPartialString = true
            };

            Assert.IsTrue(a.CheckControllerFirmwareVersion("werr18.34.56_dtere"), "TestFirmareWildCards werr18.34.56_dtere");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr13.35.56_dtere"), "TestFirmareWildCards not werr13.34.56_dtere");

            a = new ControllerVersionItem()
            {
                Enabled = true,
                Version = "12.34.5?",
                ValidType = ValidTypeEnum.Valid,
                CheckPartialString = true
            };

            Assert.IsTrue(a.CheckControllerFirmwareVersion("werr12.34.56_dtere"), "TestFirmareWildCards werr12.34.56_dtere");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr12.34.46_dtere"), "TestFirmareWildCards not werr12.34.46_dtere");

            a = new ControllerVersionItem()
            {
                Enabled = true,
                Version = "",
                ValidType = ValidTypeEnum.Valid,
                CheckPartialString = false,
                RegExValue = "12.34+(\\.\\d+)+"
            };

            Assert.IsTrue(a.CheckControllerFirmwareVersion("werr12.34.56_dtere"), "TestFirmareWildCards werr12.34.56_dtere");
            Assert.IsTrue(!a.CheckControllerFirmwareVersion("werr12.35.56_dtere"), "TestFirmareWildCards werr12.35.56_dtere");
        }

        [TestCase("41.14.8", 3, "PowerFocus6000", "Power Focus 6000", ValidTypeEnum.Valid)]
        [TestCase("41.14.8", -1, "PowerFocus6000", "Power Focus 6000", ValidTypeEnum.Valid)]
        [TestCase("41.14.8", -1, "", "Power Focus 6000", ValidTypeEnum.Valid)]
        [TestCase("41.14.8", 2, "", "Power MACS 4000", ValidTypeEnum.Invalid)]
        [TestCase("40.14.4", 2, "PowerMacs4000", "Power MACS 4000", ValidTypeEnum.Limited)]
        public async Task TestFirmwareCheck(string firmwareVersion, int systemTypeValue, string systemTypeName, string toolName, ValidTypeEnum expected)
        {
            var infos = new TighteningControllerInfos
            {
                ControllerSoftwareVersion = firmwareVersion,
                SystemTypeValue = systemTypeValue,
                SystemType = systemTypeName,
                ControllerType = toolName
            };
            await firmwareStorageService.CheckController("1", true, infos);

            var check = firmwareStorageService.GetControllerFWCheck("1");
            Assert.IsNotNull(check);
            Assert.IsTrue(check.Valid == expected, $"TestFirmwareFileVersion {toolName} {systemTypeName} {firmwareVersion}");
        }

        [Test]
        public void UpdateFirmwareTest_NotUniqueToolCheck()
        {
            var list = new FirmwareVersionList
            {
                FirmwareList = new List<OPControllerToolCheck>
                {
                    Helper.CreateToolCheck(SystemTypeEnum.MID002, "Tool", 5, "Tool", true, null),
                    Helper.CreateToolCheck(SystemTypeEnum.MID002, "Tool2", 5, "Tool2", true, null)
                }
            };
            Assert.ThrowsAsync<NotUniqueToolCheckException>(() => firmwareStorageService.UpdateFirmware(list));
        }

        [Test]
        public void UpdateFirmwareTest_NotUniqueVersion()
        {
            var list = new FirmwareVersionList
            {
                FirmwareList = new List<OPControllerToolCheck>
                {
                    Helper.CreateToolCheck(SystemTypeEnum.MID002, "Tool", 5, "Tool", true,
                        new  List<ControllerVersionItem>
                        {
                            Helper.CreateVersion("test", ValidTypeEnum.Valid, true, true),
                            Helper.CreateVersion("test", ValidTypeEnum.Limited, true, false)
                        })
                }
            };
            Assert.ThrowsAsync<NotUniqueVersionException>(() => firmwareStorageService.UpdateFirmware(list));
        }
    }
}
