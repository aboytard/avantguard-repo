using AMPServiceLib.Setup.SharedData.Communication;
using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using AvantguardSharedData.Enums;
using ConfigManagementServiceInterfaces.ConfigEntityManagement;
using ConfigManagementServiceInterfaces.DataTypes;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.Communication;
using ToolCommunicationService.DataTypes;
using ToolCommunicationServiceTests.TestClasses;

namespace ToolCommunicationServiceTests
{
    public class ConnectionCheckTests
    {
        TestConnectionCheckService connectionCheckService;
        TestStorageService firmwareStorageService;
        CommunicationProviderStub communicationProviderStub;

        [SetUp]
        public void Setup()
        {
            var testConfiguration = new Dictionary<string, string> { { "requestTimeout", "2000" } };
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(testConfiguration)
                .Build();

            firmwareStorageService = new TestStorageService();
            firmwareStorageService.Init("", "TestConfig\\TestConfiguration.json");

            communicationProviderStub = new CommunicationProviderStub();
            connectionCheckService = new TestConnectionCheckService(configuration, firmwareStorageService);
            connectionCheckService.Init(new Dictionary<ToolConnectionDetails, string> { { new() { Hostname = "127.0.0.1", Port = 4545, Type = EquipmentType.Screwdriver, SubType = "pf4000" }, "1" } },
                null,
                null,
                null,
                new ConfigEntityManagementConsumer(),
                communicationProviderStub,
                null);
        }

        [TestCase("127.0.0.1", 4545, "1", true, "41.14.8", 3, "PowerFocus6000", "Power Focus 6000", ValidTypeEnum.Valid)]
        [TestCase("127.0.0.1", 4545, "1", true, "41.14.8", 2, "", "Power MACS 4000", ValidTypeEnum.Invalid)]
        [TestCase("127.0.0.1", 4545, "1", true, "40.14.4", 2, "PowerMacs4000", "Power MACS 4000", ValidTypeEnum.Limited)]
        [TestCase("127.0.0.1", 4545, "2", false, "40.14.4", 2, "PowerMacs4000", "Power MACS 4000", ValidTypeEnum.Unknown)]
        [TestCase("127.0.0.1", 4544, "1", false, "40.14.4", 2, "PowerMacs4000", "Power MACS 4000", ValidTypeEnum.Unknown)]
        [TestCase("127.0.0.2", 4545, "1", false, "40.14.4", 2, "PowerMacs4000", "Power MACS 4000", ValidTypeEnum.Unknown)]
        public async Task TestToolConnectionCheck(string host, int port, string id, bool expectedAvailability, string firmwareVersion, int systemTypeValue, string systemTypeName, string toolName, ValidTypeEnum expected)
        {
            var infos = new TighteningControllerInfos
            {
                ControllerSoftwareVersion = firmwareVersion,
                SystemTypeValue = systemTypeValue,
                SystemType = systemTypeName,
                ControllerType = toolName
            };
            await firmwareStorageService.CheckController(id, expectedAvailability, infos);

            var result = await connectionCheckService.CheckToolConnection(new ToolConnectionDetails
            {
                Hostname = host,
                Port = port,
                Type = EquipmentType.Screwdriver,
                SubType = "pf4000"
            });

            var expectedStatus = expectedAvailability ? Availability.Available : Availability.Unavailable;
            Assert.IsTrue(result.Availability == expectedStatus);
            Assert.IsTrue(result.Validity == expected);
            if (expectedAvailability)
                Assert.IsTrue(result.FirmwareVersion == firmwareVersion);
            else
                Assert.IsNull(result.FirmwareVersion);
        }

        public static IEnumerable<TestCaseData> ConnectionInfosTestData()
        {
            yield return new TestCaseData(
                "AvailableConfigured",
                new List<EntityHierarchyEntry> {
                    GenerateAsset(Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"), "ScrewdriverEquipment", "127.0.0.1", 4545)
                },
                new List<string> { "1" }, true,
                new Dictionary<ToolConnectionDetails, TighteningControllerInfos> {
                   {
                       new ToolConnectionDetails{Hostname = "127.0.0.1", Port = 4545, Type = EquipmentType.Screwdriver, SubType = "pf4000" },
                       new TighteningControllerInfos
                       {
                            ControllerSoftwareVersion = "41.14.8",
                            SystemTypeValue = 3,
                            SystemType =  "PowerFocus6000",
                            ControllerType = "Power Focus 6000"
                       } } },
                new Dictionary<Guid, ToolConnectionCheckResult> {
                    { Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"),
                        new ToolConnectionCheckResult {
                            Availability = Availability.Available,
                            IsConfigured = true,
                            FirmwareVersion = "41.14.8",
                            Validity = ValidTypeEnum.Valid
                        }
                    }
                }
            );

            yield return new TestCaseData(
                "AvailableConfiguredUnknown",
                new List<EntityHierarchyEntry> {
                    GenerateAsset(Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"), "ScrewdriverEquipment", "127.0.0.1", 4545)
                },
                new List<string> { "1" }, true,
                new Dictionary<ToolConnectionDetails, TighteningControllerInfos> {
                   {
                       new ToolConnectionDetails{Hostname = "127.0.0.1", Port = 4545, Type = EquipmentType.Screwdriver, SubType = "pf4000" },
                       new TighteningControllerInfos
                       {
                            ControllerSoftwareVersion = "14.13.0",
                            SystemTypeValue = 3,
                            SystemType =  "PowerFocus6000",
                            ControllerType = "Power Focus 6000"
                       } } },
                new Dictionary<Guid, ToolConnectionCheckResult> {
                    { Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"),
                        new ToolConnectionCheckResult {
                            Availability = Availability.Available,
                            IsConfigured = true,
                            FirmwareVersion = "14.13.0",
                            Validity = ValidTypeEnum.Unknown
                        }
                    }
                }
            );

            yield return new TestCaseData(
                "AvailableNotConfigured",
               new List<EntityHierarchyEntry> {
                    GenerateAsset(Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"), "ScrewdriverEquipment", "127.0.0.1", 4546)
               },
               new List<string> { "1" }, true,
               new Dictionary<ToolConnectionDetails, TighteningControllerInfos> {
                   {
                       new ToolConnectionDetails{Hostname = "127.0.0.1", Port = 4546, Type = EquipmentType.Screwdriver, SubType = "pf4000" },
                       new TighteningControllerInfos
                       {
                            ControllerSoftwareVersion = "41.14.8",
                            SystemTypeValue = 3,
                            SystemType =  "PowerFocus6000",
                            ControllerType = "Power Focus 6000"
                       } } },
               new Dictionary<Guid, ToolConnectionCheckResult> {
                    {
                       Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"),
                        new ToolConnectionCheckResult {
                            Availability = Availability.Available,
                            IsConfigured = false,
                            FirmwareVersion = "41.14.8",
                            Validity = ValidTypeEnum.Valid
                        }
                    }
               }
           );

            yield return new TestCaseData(
                "NotValidNotConfigured",
               new List<EntityHierarchyEntry> {
                    GenerateAsset(Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"), "ScrewdriverEquipment", "", 4546)
               },
               new List<string> { }, true,
               new Dictionary<ToolConnectionDetails, TighteningControllerInfos> { },
               new Dictionary<Guid, ToolConnectionCheckResult> {
                    {
                       Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"),
                        new ToolConnectionCheckResult {
                            Availability = Availability.Invalid,
                            IsConfigured = false,
                            FirmwareVersion = null,
                            Validity = ValidTypeEnum.Unknown
                        }
                    }
               }
           );

            yield return new TestCaseData(
                "NotAvailableConfigured",
               new List<EntityHierarchyEntry> {
                    GenerateAsset(Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"), "ScrewdriverEquipment", "127.0.0.1", 4545)
               },
               new List<string> { }, true,
               new Dictionary<ToolConnectionDetails, TighteningControllerInfos> { },
               new Dictionary<Guid, ToolConnectionCheckResult> {
                    {
                       Guid.Parse("1E85C48F-EB41-48B3-A146-050BB53E9061"),
                        new ToolConnectionCheckResult {
                            Availability = Availability.Unavailable,
                            IsConfigured = true,
                            FirmwareVersion = null,
                            Validity = ValidTypeEnum.Unknown
                        }
                    }
               }
           );
        }

        [TestCaseSource(nameof(ConnectionInfosTestData))]
        public async Task TestGetToolConnectionInfo(string name, List<EntityHierarchyEntry> entities,
            IList<string> ids,
            bool expectedAvailability,
            Dictionary<ToolConnectionDetails, TighteningControllerInfos> expectedInfos,
            Dictionary<Guid, ToolConnectionCheckResult> expected)
        {
            for (int i = 0; i < ids.Count(); i++)
            {
                await firmwareStorageService.CheckController(ids[i], expectedAvailability,
                    expectedInfos.Values.ToList()[i]);
            }

            connectionCheckService.Entities = entities;
            connectionCheckService.ExpectedInfos = expectedInfos;
            var result = await connectionCheckService.GetToolConnectionInfos();

            Assert.AreEqual(result.Count, expected.Count);
            foreach (var key in result.Keys)
            {
                Assert.Contains(key, expected.Keys);
                Assert.AreEqual(result[key].Availability, expected[key].Availability);
                Assert.AreEqual(result[key].FirmwareVersion, expected[key].FirmwareVersion);
                Assert.AreEqual(result[key].IsConfigured, expected[key].IsConfigured);
                Assert.AreEqual(result[key].Validity, expected[key].Validity);
            }
        }

        [TestCaseSource(nameof(ConnectionInfosTestData))]
        public async Task TriggerCoonectionCheckTest(string name, List<EntityHierarchyEntry> entities,
            IList<string> ids,
            bool expectedAvailability,
            Dictionary<ToolConnectionDetails, TighteningControllerInfos> expectedInfos,
            Dictionary<Guid, ToolConnectionCheckResult> expected)
        {
            for (int i = 0; i < ids.Count(); i++)
            {
                await firmwareStorageService.CheckController(ids[i], expectedAvailability,
                    expectedInfos.Values.ToList()[i]);
            }

            connectionCheckService.Entities = entities;
            connectionCheckService.ExpectedInfos = expectedInfos;

            Assert.True(communicationProviderStub.PublishedMessages.Count == 0);

            await communicationProviderStub.ImmitateCommand(new EventMessage()
            {
                Header = new()
                {
                    Receivers = new[] { MessageReceivers.FirmwareCheckServiceService },
                    Subject = "ToolConnectionCheck"
                },
                Data = JObject.FromObject(new ConnectionCheckIdData
                {
                    CheckId = "now"
                })
            });

            await Task.Delay(500);

            Assert.True(communicationProviderStub.PublishedMessages.Count == expected.Count + 1);
            foreach (var eventMessage in communicationProviderStub.PublishedMessages)
            {
                if (eventMessage.Data["connectionCheck"] != null)
                {
                    var id = Guid.Parse(eventMessage.Data["id"].ToString());
                    var connectionCheck = JsonConvert.DeserializeObject<ToolConnectionCheckResult>(eventMessage.Data["connectionCheck"].ToString());

                    Assert.Contains(id, expected.Keys);
                    Assert.AreEqual(connectionCheck.Availability, expected[id].Availability);
                    Assert.AreEqual(connectionCheck.FirmwareVersion, expected[id].FirmwareVersion);
                    Assert.AreEqual(connectionCheck.IsConfigured, expected[id].IsConfigured);
                    Assert.AreEqual(connectionCheck.Validity, expected[id].Validity);
                }
                else if (eventMessage.Data["checkResult"] != null)
                {
                    var result = bool.Parse(eventMessage.Data["checkResult"].ToString());
                    Assert.IsTrue(result);
                }
            }
        }

        [Test]
        public async Task TestCheckAbort()
        {
            var tools = Enumerable.Range(1, 10)
                .Select(n => GenerateAsset(Guid.NewGuid(), "ScrewdriverEquipment", "127.0.0.1", 4545 + n));

            connectionCheckService.Entities = tools;

            Assert.True(communicationProviderStub.PublishedMessages.Count == 0);

            await communicationProviderStub.ImmitateCommand(new EventMessage()
            {
                Header = new()
                {
                    Receivers = new[] { MessageReceivers.FirmwareCheckServiceService },
                    Subject = "ToolConnectionCheck"
                },
                Data = JObject.FromObject(new ConnectionCheckIdData
                {
                    CheckId = "now"
                })
            });

            await communicationProviderStub.ImmitateCommand(new EventMessage()
            {
                Header = new()
                {
                    Receivers = new[] { MessageReceivers.FirmwareCheckServiceService },
                    Subject = "ToolConnectionCheckAbort"
                },
                Data = JObject.FromObject(new ConnectionCheckIdData
                {
                    CheckId = "now"
                })
            });

            await Task.Delay(500);

            Assert.True(communicationProviderStub.PublishedMessages.Count > 0);
            Assert.True(communicationProviderStub.PublishedMessages.Count < 10);
            foreach (var eventMessage in communicationProviderStub.PublishedMessages)
            {
                if (eventMessage.Data["checkResult"] != null)
                {
                    var result = bool.Parse(eventMessage.Data["checkResult"].ToString());
                    Assert.IsFalse(result);
                }
            }

        }

        private static EntityHierarchyEntry GenerateAsset(Guid id, string type, string host, int port)
        {
            return new EntityHierarchyEntry
            {
                Parent = new EntityContainer(id, type, "1", new JObject
                {
                    ["connection"] = new JObject
                    {
                        ["hostname"] = host,
                        ["port"] = port
                    },
                    ["type"] = (int)EquipmentType.Screwdriver,
                    ["subType"] = "pf4000",
                }, null, null, null, null, null, null)
            };
        }
    }
}
