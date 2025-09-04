using AMPServiceLib.Setup.EventLogging;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace ModbusServiceTests.Stubs
{
    public class EventLoggingConsumerStub : EventLoggingConsumer
    {
        private readonly BufferBlock<LogEvent> logEventsQueue = new BufferBlock<LogEvent>();

        public override async Task AddLogEventAsync(LogEvent logEventToAdd, CancellationToken ct = default)
        {
            await logEventsQueue.SendAsync(logEventToAdd);
        }

        public async Task<LogEvent> GetNextLogEventAsync() => await logEventsQueue.ReceiveAsync();
    }
}
