using AvantguardServiceInterfaces.Configuration;
using ConfigManagementServiceInterfaces.DataTypes;
using Microsoft.Extensions.Configuration;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.Services;

namespace ToolCommunicationServiceTests.TestClasses
{
    internal class TestConnectionCheckService : ConnectionCheckService
    {
        public TestConnectionCheckService(IConfiguration configuration, TestStorageService storageService)
            : base(configuration, storageService)
        {

        }
        public IEnumerable<EntityHierarchyEntry> Entities { get; set; }

        public Dictionary<ToolConnectionDetails, TighteningControllerInfos> ExpectedInfos { get; set; }

        protected override async Task<TighteningControllerInfos> GetTighteningControllerInfo(ToolConnectionDetails connection)
        {
            return await Task.Run(() => ExpectedInfos?.ContainsKey(connection) ?? false ? ExpectedInfos[connection] : null);
        }
        protected override async Task<IEnumerable<EntityHierarchyEntry>> GetEntitiesHierarchy()
        {
            return await Task.Run(() => Entities);
        }
    }
}
