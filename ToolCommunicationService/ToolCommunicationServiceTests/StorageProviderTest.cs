using AMPServiceLib;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NUnit.Framework;
using ToolCommunicationService.DataTypes;
using ToolCommunicationService.StorageProvider;

namespace ToolCommunicationServiceTests
{
    [TestFixture]
    public class StorageProviderTest
    {
        ILogger logger = Logging.Factory.CreateLogger<StorageProviderTest>();
        DirectoryInfo workDir;
        SQLStorageProvider storage;

        [SetUp]
        public void Setup()
        {
            workDir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
            storage = new SQLStorageProvider("TestConfig\\TestConfiguration.json", workDir.FullName, logger);
        }

        [TearDown]
        public void Cleanup()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Directory.Delete(workDir.FullName, true);
        }

        [Test]
        public async Task GetFirmwareAfterInitTest()
        {
            var list = await storage.GetFirmwareList();
            var originalList = JsonConvert.DeserializeObject<List<OPControllerToolCheck>>(File.ReadAllText("TestConfig\\TestConfiguration.json"));

            Assert.IsTrue(list.FirmwareList.Count() == originalList.Count());
            list.FirmwareList.ToList().ForEach(tc => Assert.IsTrue(originalList.Contains(tc)));
        }

        [Test]
        public async Task AppendFirmwareTest()
        {
            var listBefore = await storage.GetFirmwareList();

            var newToolCheck = Helper.CreateToolCheck(SystemTypeEnum.MID002, "Tool", 5, "Tool", true,
                        new List<ControllerVersionItem>
                        {
                            Helper.CreateVersion("test", ValidTypeEnum.Valid, true, true),
                            Helper.CreateVersion("test1", ValidTypeEnum.Limited, true, false)
                        });

            var toAppend = new FirmwareVersionList
            {
                FirmwareList = new List<OPControllerToolCheck>
                {
                    newToolCheck
                }
            };

            Assert.IsFalse(listBefore.FirmwareList.Contains(newToolCheck));

            await storage.UpdateFirmware(toAppend.FirmwareList.ToDictionary(fw => fw.SystemTypeValue, fw => fw));

            var listAfter = await storage.GetFirmwareList();
            Assert.Contains(newToolCheck, listAfter.FirmwareList.ToArray());
        }

        [Test]
        public async Task UpdateFirmwareTest()
        {
            var listBefore = await storage.GetFirmwareList();
            var existing = listBefore.FirmwareList.First();

            existing.ToolTypeName = "UpdateFirmwareTest";
            existing.ControllerVersionItems.First().Enabled = !existing.ControllerVersionItems.First().Enabled;
            existing.ControllerVersionItems.First().Description = "UpdateFirmwareTest";

            await storage.UpdateFirmware(listBefore.FirmwareList.ToDictionary(fw => fw.SystemTypeValue, fw => fw));

            var listAfter = await storage.GetFirmwareList();
            listAfter.FirmwareList.ToList().ForEach(tc => Assert.Contains(tc, listAfter.FirmwareList.ToArray()));
        }

        [Test]
        public async Task RemoveFirmwareTest()
        {
            var listBefore = await storage.GetFirmwareList();
            listBefore.FirmwareList.RemoveAt(0);
            listBefore.FirmwareList.First().ControllerVersionItems.RemoveAt(0);

            await storage.UpdateFirmware(listBefore.FirmwareList.ToDictionary(fw => fw.SystemTypeValue, fw => fw));

            var listAfter = await storage.GetFirmwareList();
            Assert.IsTrue(listAfter.FirmwareList.Count() == listBefore.FirmwareList.Count());
            listAfter.FirmwareList.ToList().ForEach(tc => Assert.Contains(tc, listAfter.FirmwareList.ToArray()));
        }

        [Test]
        public async Task CombinedUpdateFirmwareTest()
        {
            var listBefore = await storage.GetFirmwareList();

            // remove some items
            listBefore.FirmwareList.RemoveAt(0);
            listBefore.FirmwareList.First().ControllerVersionItems.RemoveAt(0);
            // update some items 
            listBefore.FirmwareList.First().ControllerVersionItems.First().Version = "UpdatedVersion";
            listBefore.FirmwareList.First().ToolTypeName = "UpdatedToolTypeName";
            // add new Items:
            listBefore.FirmwareList.First().ControllerVersionItems.Add(Helper.CreateVersion("CombinedUpdateFirmwareTest", ValidTypeEnum.Limited, true, true));
            listBefore.FirmwareList.Add(Helper.CreateToolCheck(SystemTypeEnum.Configuration, "CombinedUpdateFirmwareTest", 10, "CombinedUpdateFirmwareTest", true,
                new List<ControllerVersionItem> { Helper.CreateVersion("CombinedUpdateFirmwareTest2", ValidTypeEnum.Limited, true, true) }));


            await storage.UpdateFirmware(listBefore.FirmwareList.ToDictionary(fw => fw.SystemTypeValue, fw => fw));

            var listAfter = await storage.GetFirmwareList();
            Assert.IsTrue(listAfter.FirmwareList.Count() == listBefore.FirmwareList.Count());
            listAfter.FirmwareList.ToList().ForEach(tc => Assert.Contains(tc, listAfter.FirmwareList.ToArray()));
        }

        [TestCase(2, "PowerMacs4000", "Power MACS 4000", SystemTypeEnum.DefaultItem, "PowerMacs4000")]
        [TestCase(-1, "PowerMacs4000", "Power MACS 4000", SystemTypeEnum.DefaultItem, "PowerMacs4000")]
        [TestCase(-1, "", "Power MACS 4000", SystemTypeEnum.DefaultItem, "PowerMacs4000")]
        [TestCase(-1, "", "", SystemTypeEnum.DefaultItem, null)]
        public async Task TestFirmwareCheck(int systemTypeValue, string systemTypeName, string toolName, SystemTypeEnum typeEnum, string expectedName)
        {
            OPControllerToolCheck result;
            if (systemTypeValue >= 0)
                result = await storage.GetToolCheckByToolSystemType(systemTypeValue);
            else if (!string.IsNullOrEmpty(systemTypeName))
                result = await storage.GetToolCheckByToolSystemType(systemTypeName);
            else if (!string.IsNullOrEmpty(toolName))
                result = await storage.GetToolCheckByToolName(toolName);
            else
                result = await storage.GetToolCheckByToolSystemType(typeEnum);

            Assert.NotNull(result);
            Assert.IsTrue(expectedName == result.SystemTypeName);
        }
    }
}
