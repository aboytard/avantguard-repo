using AMPServiceLib;
using Microsoft.Extensions.Logging;

namespace HelpFeatureService
{
    internal class HelpSearchLogger : ILoggerProvider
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
