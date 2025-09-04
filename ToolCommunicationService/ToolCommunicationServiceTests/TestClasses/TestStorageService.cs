using Microsoft.Extensions.Logging;
using ToolCommunicationService.Interfaces;
using ToolCommunicationService.Services;

namespace ToolCommunicationServiceTests.TestClasses
{
    internal class TestStorageService : StorageService
    {
        public TestStorageService() : base()
        {

        }

        protected override IStorageProvider CreateStorageProvider(string path, string workingDir, ILogger logger) =>
            new TestStorageProvider(path);

    }
}
