using AMPServiceLib;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData;
using AMPServiceLib.Setup.SharedData.Communication;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardServiceInterfaces.ToolCheckCalibration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using ServiceInterfaces.Notifications;
using ServiceInterfaces.SharedData.Notifications;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCalibrationCheckService.CustomException;
using ToolCheckCalibrationService;

namespace ToolCalibrationCheckService
{
    public class CalibrationProcessor : IDisposable
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<CalibrationProcessor>();
        private const string ResultIdentifierString = "Tool-Calibration";

        private TaskCompletionSource calibrationPerformed;
        private TighteningControlConsumer tighteningControlConsumer;
        private CommunicationProvider communicationProvider;
        private ToolCalibrationInfos calibrationInfos;
        private string equipmentIndex;
        private ToolCheckCalibrationProvider toolCalibrationProvider;
        private NotificationServiceConsumer notificationServiceConsumer;
        private IEnumerable<string> stationNames;
        private ToolCalibrationEventInfo toolCalibrationEventInfo;
        private CancellationTokenSource processorRunningCancellationTokenSource;

        protected ulong? calibrationTighteningActionId;
        protected Dictionary<string, TaskCompletionSource> stationCalibrationTimeoutCompletionSources;
        protected CancellationTokenSource stationWaitCancellationToken;

        public delegate void CalibrationStoppedDelegate();
        public CalibrationStoppedDelegate OnCalibrationStopped;

        private bool isLoosening;
        private int countOfTightenings;
        private TaskCompletionSource tighteningCompletionSource;
        private CancellationTokenSource checkActionRunning;

        private Guid notificationId;

        public CalibrationProcessor(TighteningControlConsumer tighteningControlConsumer,
            CommunicationProvider communicationProvider,
            ToolCheckCalibrationProvider toolCalibrationProvider,
            NotificationServiceConsumer notificationServiceConsumer,
            ToolCalibrationInfos calibrationInfos,
            string equipmentIndex,
            IEnumerable<string> stationNames) 
        {
            this.tighteningControlConsumer = tighteningControlConsumer;
            this.calibrationInfos = calibrationInfos;
            if(calibrationInfos.LooseningInfo == null)
            {
                calibrationInfos.LooseningInfo = new LooseningInfo() { Enabled = false };
            }
            this.communicationProvider = communicationProvider;
            this.toolCalibrationProvider = toolCalibrationProvider;
            this.notificationServiceConsumer = notificationServiceConsumer;
            this.stationNames = stationNames;
            this.equipmentIndex = equipmentIndex;

            stationCalibrationTimeoutCompletionSources = new();
            this.toolCalibrationProvider.StartToolCalibrationCommandHandler += HandleStartToolCheck;
            toolCalibrationEventInfo = new ToolCalibrationEventInfo() 
            { 
                ToolDescriptor = tighteningControlConsumer.Descriptors,
            };

            notificationId = new Guid();
        }

        public async Task PerformToolCheck(int calibrationStationTimeout)
        {
            try
            {
                tighteningControlConsumer.NewTighteningResultEvent += (ulong? actionId, int? stepId, TighteningResult result) 
                    =>  NewTighteningResultEventHandler(actionId, stepId, result, equipmentIndex);
                tighteningControlConsumer.TighteningActionCompletedEvent += (ulong actionId, ActionCompletedStatusEnum actionCompletedStatus, RequestStatusEnum errorStatus)
                    => TighteningActionCompletedEventHandler(actionId, actionCompletedStatus, errorStatus, equipmentIndex);
                tighteningControlConsumer.ControlAvailabilityChangedEvent += (bool isAvailable, TighteningControllerInfos tighteningControllerInfos)
                    => ControlAvailabilityChangedEventHandler(isAvailable, tighteningControllerInfos, equipmentIndex);     
                await toolCalibrationProvider.AskForToolCalibrationEventAsync(toolCalibrationEventInfo);

                await StartCheckAction(calibrationStationTimeout);
            }
            catch (Exception ex)
            {
                logger.LogError("StartCalibration : {errorMessage}", ex.Message);
            }
        }

        public bool IsCalibrationFinished => calibrationPerformed.Task.IsCompleted;
        public bool IsCalibrationAborted => checkActionRunning.Token.IsCancellationRequested;

        protected Task HandleStartToolCheck(ToolCalibrationCommandInfo toolCalibrationCommandInfo)
        {
            if(tighteningControlConsumer.Descriptors.Equals(toolCalibrationCommandInfo.ToolDescriptor))
            {
                if (toolCalibrationCommandInfo.StationName != null && stationCalibrationTimeoutCompletionSources.ContainsKey(toolCalibrationCommandInfo.StationName))
                {
                    stationCalibrationTimeoutCompletionSources[toolCalibrationCommandInfo.StationName].TrySetResult();
                    logger.LogInformation("Calibration launched From Station : {stationName}", toolCalibrationCommandInfo.StationName);
                }
            }
            return Task.CompletedTask;
        }

        protected async virtual Task StartCheckAction(int stationTimeout)
        {
            stationWaitCancellationToken = new CancellationTokenSource(stationTimeout);
            calibrationPerformed = new TaskCompletionSource();
            foreach (var stationName in stationNames)
            {
                if(stationCalibrationTimeoutCompletionSources.ContainsKey(stationName))
                    stationCalibrationTimeoutCompletionSources[stationName] = new TaskCompletionSource();
                else
                    stationCalibrationTimeoutCompletionSources.TryAdd(stationName, new TaskCompletionSource());
            }
            try
            {
                await Task.WhenAll(stationCalibrationTimeoutCompletionSources.Select(kvp => kvp.Value.Task.WaitAsync(stationWaitCancellationToken.Token)));
                logger.LogInformation("Calibration Launch From Station");
                await CheckTool();
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Calibration started by CalibrationTimeout");
                await CheckTool();
            }
            finally
            {
                foreach (var stationName in stationNames)
                {
                    stationCalibrationTimeoutCompletionSources.Remove(stationName);
                }
            }
        }

        protected async Task NewTighteningResultEventHandler(ulong? actionId, int? stepId, TighteningResult result, string equipmentId)
        {
            if (equipmentId == this.equipmentIndex && calibrationTighteningActionId.Equals(actionId)) 
            {
                logger.LogInformation("Send Result from {equipmentId }for {actionId}", equipmentId, actionId);
                var resultDto = new ToolCalibrationResultDTO(result, equipmentId);
                await SendMessageToFrontend(JObject.FromObject(resultDto), ToolCalibrationSubject.CalibrationTighteningResult);
            }
        }

        protected async Task TighteningActionCompletedEventHandler(ulong actionId, ActionCompletedStatusEnum actionCompletedStatus, RequestStatusEnum errorStatus, string equipmentId)
        {
            if(equipmentId == this.equipmentIndex && calibrationTighteningActionId.Equals(actionId))
            {
                logger.LogInformation("TighteningActionCompletedEventHandler actionId : {calibrationTighteningActionId}", calibrationTighteningActionId);
                tighteningCompletionSource.TrySetResult();
                if (calibrationInfos.LooseningInfo.Enabled ? countOfTightenings == calibrationInfos.NumberOfTightening * 2 : countOfTightenings == calibrationInfos.NumberOfTightening)
                {
                    var actionCompletedMessage = new ToolCalibrationActiontDTO() { EquipmentIndex = equipmentId };
                    logger.LogInformation("-Calibration is finished with {number} of tightenings", countOfTightenings);
                    await SendMessageToFrontend(JObject.FromObject(actionCompletedMessage), ToolCalibrationSubject.CalibrationActionFinished);
                    await StopCheck(actionId);
                }
            }
        }

        protected async Task ControlAvailabilityChangedEventHandler(bool isAvailable, TighteningControllerInfos tighteningControllerInfos, string equipmentId)
        {
            if(!isAvailable)
            {
                logger.LogCritical($"Equipment {equipmentId} availability changed Unavailable");
                var toolDisconnectedMessage = new ToolConnectionStateChangedDTO() { EquipmentIndex = equipmentId };
                await SendMessageToFrontend(JObject.FromObject(toolDisconnectedMessage), ToolCalibrationSubject.ToolConnectionLost);
                await StopCheck(null);
            }
        }

        private async Task CheckTool()
        {
            checkActionRunning = new CancellationTokenSource();
            await ShowNotification();
            await PerformCheckTighteningTask();
        }

        private Task PerformCheckTighteningTask()
        {
            processorRunningCancellationTokenSource = new();
            countOfTightenings = 0;
            isLoosening = false;
            var numberOfTighteningAction = calibrationInfos.LooseningInfo.Enabled ? calibrationInfos.NumberOfTightening * 2 :
                calibrationInfos.NumberOfTightening ;
            Task.Run(async () =>
            {
                processorRunningCancellationTokenSource.Token.ThrowIfCancellationRequested();
                for (countOfTightenings = 0; countOfTightenings < numberOfTighteningAction; countOfTightenings++)
                {

                    checkActionRunning.Token.ThrowIfCancellationRequested();
                    tighteningCompletionSource = new();

                    logger.LogWarning("Start the next tightening");
                    var (actionId, requestStatus) = await tighteningControlConsumer.StartTighteningActionAsync(
                        CreateStartTighteningActionRequestMessage(countOfTightenings, isLoosening ? calibrationInfos.LooseningInfo.Pset : calibrationInfos.Pset));
                    
                    if(actionId == null)
                    {
                        var errorMessage = $"Error occured in the controller while trying to launch a tightening from {equipmentIndex} with status : {requestStatus}";
                        logger.LogError(errorMessage);
                        throw new ControllerException(errorMessage);
                    }

                    calibrationTighteningActionId = actionId;
                    logger.LogInformation("Started the next tightening with the actionId : {id}", actionId);
                    await tighteningCompletionSource.Task;
                    if (calibrationInfos.LooseningInfo.Enabled)
                        isLoosening = !isLoosening;
                }
                await calibrationPerformed.Task;

            },
            processorRunningCancellationTokenSource.Token);
            return Task.CompletedTask;
        }

        protected virtual StartTighteningActionRequestMessage CreateStartTighteningActionRequestMessage(int stepId, string pset)
        {
            return new StartTighteningActionRequestMessage()
            {
                TighteningProgramSequence = new List<TighteningProgramStep>()
                    {
                        new TighteningProgramStep()
                        {
                            TighteningProgramId = pset,
                            Mno = 0,
                            StepId = stepId,
                        }
                    },
                ResultIdentifiers = new string[] { ResultIdentifierString },
            };
        }

        public async Task StopCheck(ulong? calibrationActionId)
        {
            if (tighteningControlConsumer != null)
            {
                if (!calibrationPerformed.Task.IsCompleted)
                {
                    if (calibrationActionId == null)
                    {
                        checkActionRunning.Cancel();
                        checkActionRunning.Dispose();
                        await tighteningControlConsumer.AbortTighteningActionAsync(calibrationActionId);
                    }
                    calibrationPerformed.TrySetResult();
                }

                tighteningControlConsumer.NewTighteningResultEvent -= (ulong? actionId, int? stepId, TighteningResult result)
                    => NewTighteningResultEventHandler(actionId, stepId, result, equipmentIndex);
                tighteningControlConsumer.TighteningActionCompletedEvent -= (ulong actionId, ActionCompletedStatusEnum actionCompletedStatus, RequestStatusEnum errorStatus)
                    => TighteningActionCompletedEventHandler(actionId, actionCompletedStatus, errorStatus, equipmentIndex);
                tighteningControlConsumer.ControlAvailabilityChangedEvent -= (bool isAvailable, TighteningControllerInfos tighteningControllerInfos)
                    => ControlAvailabilityChangedEventHandler(isAvailable, tighteningControllerInfos, equipmentIndex);
            }
            await toolCalibrationProvider.PublishReinstateToolEventAsync(toolCalibrationEventInfo);
            await HideNotification();
            OnCalibrationStopped?.Invoke();
        }

        private async Task ShowNotification()
        {
            foreach(var stationName in stationNames)
            {
                var interpolationData = new Dictionary<string, string>();
                interpolationData.Add(stationName,equipmentIndex);

                await notificationServiceConsumer.ShowNotificationAsync(new Notification()
                {
                    Id = notificationId,
                    Header = new NotificationHeader()
                    {
                        Type = ServiceInterfaces.SharedData.Notifications.NotificationTypeEnum.Information,
                        DisplayArea = DisplayAreaEnum.OgEquipment,
                        Source = "tool-check-calibration-service",
                        Target = stationName,
                        ShowToast = true,
                        ShowForever = true,
                        ShouldBeAcknowledged = true
                    },
                    Body = new NotificationBody()
                    {
                        Message = "tool check is ongoing for equipment :" + equipmentIndex, 
                        AdditionalInfo = "tool maintenance launched for tool : " + equipmentIndex,
                        InterpolationData = interpolationData
                    }
                });
            }
        }

        private async Task HideNotification()
        {
            await notificationServiceConsumer.HideNotificationAsync(notificationId);
        }

        protected async Task SendMessageToFrontend(JObject data, ToolCalibrationSubject toolCalibration)
        {
            var message = new EventMessage()
            {
                Header = new MessageHeader()
                {
                    Sender = MessageReceivers.ToolCalibrationCheckService,
                    Receivers = new List<string>() { MessageReceivers.FrontEnd },
                    Subject = toolCalibration.ToString()
                },
                Data = data,
            };
            await communicationProvider.PublishCommunicationEventAsync(message);
        }

        public void Dispose()
        {
            if (processorRunningCancellationTokenSource != null)
            {
                processorRunningCancellationTokenSource.Cancel();
                processorRunningCancellationTokenSource.Dispose();
                processorRunningCancellationTokenSource = null;
            }
        }
    }
}
