using AMPServiceLib;
using Microsoft.Extensions.Logging;

namespace ToolCalibrationCheckService
{
    internal class ToolCalibrationLogger : ILoggerProvider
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
