using AMPServiceLib;
using Microsoft.Extensions.Logging;

namespace ToolCommunicationService
{
    class ToolCommunicationLogger : ILoggerProvider
    {
        public void Dispose()
        {
        }

        public ILogger CreateLogger(string categoryName)
        {
            return Logging.Factory.CreateLogger(categoryName);
        }
    }
}
