using ServiceInterfaces.Notifications;
using ServiceInterfaces.SharedData.Notifications;

namespace ToolCalibrationCheckServiceTests.Stubs
{
    public class NotificationServiceConsumerStub : NotificationServiceConsumer
    {
        public override async Task ShowNotificationAsync(Notification notification, CancellationToken ct = default)
        {
            await Task.CompletedTask;
        }

        public override async Task HideNotificationAsync(Guid id, CancellationToken ct = default)
        {
            await Task.CompletedTask;
        }
    }
}
