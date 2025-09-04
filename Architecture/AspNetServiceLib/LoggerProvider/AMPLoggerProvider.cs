using AMPServiceLib;
using Microsoft.Extensions.Logging;

namespace AspNetServiceLib.LoggerProvider
{
    /// <summary>
    /// Provides a standard AMP logger object.
    /// </summary>
    public class AMPLoggerProvider : ILoggerProvider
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
