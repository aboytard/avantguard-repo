using AMPServiceLib;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;
using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using AvantguardSharedData.Enums;
using AvantguardSharedData.Utils;
using ConfigManagementServiceInterfaces.ConfigEntityManagement;
using ConfigManagementServiceInterfaces.DataTypes;
using MessageLibrary;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using OpenProtocolFramework.LayerImplementations.CommunicationLayer;
using OpenProtocolFramework.LayerImplementations.TransportLayer;
using OpenProtocolFramework.LayerInterfaces.OpenProtocolLayer;
using ServiceInterfaces.DeviceStatus;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.Communication;
using ToolCommunicationService.DataTypes;

namespace ToolCommunicationService.Services
{
    public class ConnectionCheckService
    {
        private const string ToolConnectionCheckCommand = "ToolConnectionCheck";
        private const string ToolConnectionCheckAbortCommand = "ToolConnectionCheckAbort";
        private readonly ILogger logger = Logging.Factory.CreateLogger<ConnectionCheckService>();

        private Dictionary<ToolConnectionDetails, string> controllerConnectionToIdMap;
        private IEnumerable<ConnectionConfiguration> scanners;
        private IEnumerable<ConnectionConfiguration> ioDevices;
        private IEnumerable<ConnectionConfiguration> printers;
        private readonly Dictionary<ToolConnectionDetails, ControllerCheckItem> notConfiguredChecks = new();

        protected ConfigEntityManagementConsumer configConsumer;
        protected CommunicationProvider communicationProvider;
        protected DeviceStatusConsumer deviceStatusConsumer;

        protected int RequestTimout { get; set; }
        protected int HighestCommunicationStartRevision { get; set; }

        private readonly StorageService storageService;
        private readonly SemaphoreSlim checkMutex = new(1);

        private Dictionary<string, CancellationTokenSource> connectionCheckCancellations = new();
        private readonly SemaphoreSlim checkCommandHandlerMutex = new(1);

        public ConnectionCheckService(IConfiguration configuration, StorageService storageService)
        {
            this.storageService = storageService;

            RequestTimout = configuration.GetValue<int>("requestTimeout");
            HighestCommunicationStartRevision = configuration.GetValue<int>("highestCommunicationStartRevision");
        }

        public void Init(
            Dictionary<ToolConnectionDetails, string> controllerConnectionToIdMap,
            IEnumerable<ConnectionConfiguration> scanners,
            IEnumerable<ConnectionConfiguration> ioDevices,
            IEnumerable<ConnectionConfiguration> printers,
            ConfigEntityManagementConsumer configConsumer,
            CommunicationProvider communicationProvider,
            DeviceStatusConsumer deviceStatusConsumer)
        {
            this.controllerConnectionToIdMap = controllerConnectionToIdMap;
            this.scanners = scanners;
            this.ioDevices = ioDevices;
            this.printers = printers;

            this.configConsumer = configConsumer;

            if (this.communicationProvider != null)
            {
                communicationProvider.SendCommunicationEventHandler -= HandleCommunicationCommand;
                this.communicationProvider.Dispose();
            }
            this.communicationProvider = communicationProvider;
            communicationProvider.SendCommunicationEventHandler += HandleCommunicationCommand;

            this.deviceStatusConsumer = deviceStatusConsumer;
        }

        public async Task<ToolConnectionCheckResult> CheckToolConnection(ToolConnectionDetails connection, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            bool isConfigured = false;

            Availability isAvailable = Availability.Unavailable;
            string firmware = null;
            ValidTypeEnum validity = ValidTypeEnum.Unknown;
            DateTime? lastSuccessfulCheck = null;
            switch (connection.Type)
            {
                case EquipmentType.Screwdriver:
                    isConfigured = controllerConnectionToIdMap != null && controllerConnectionToIdMap.ContainsKey(connection);
                    if (isConfigured)
                    {
                        var id = controllerConnectionToIdMap[connection];
                        var fwCheck = storageService.GetControllerCheck(id);
                        if (fwCheck != null)
                        {
                            isAvailable = fwCheck.IsAvailable ? Availability.Available : Availability.Unavailable;
                            firmware = fwCheck.ControllerInfo.ControllerSoftwareVersion;
                            validity = fwCheck.CheckItem.ValidType;
                            lastSuccessfulCheck = fwCheck.Timestamp;
                        }
                    }
                    else
                    {
                        try
                        {
                            checkMutex.Wait();
                            var infos = await GetTighteningControllerInfo(connection);
                            ct.ThrowIfCancellationRequested();
                            var toolCheck = await storageService.FindToolCheckForController(infos.ControllerSoftwareVersion, infos.SystemTypeValue, infos.SystemType, infos.ControllerType);
                            if (toolCheck != null)
                            {
                                notConfiguredChecks[connection] = new ControllerCheckItem
                                {
                                    IsAvailable = true,
                                    ControllerInfo = infos,
                                    CheckItem = toolCheck,
                                    Timestamp = DateTime.Now
                                };
                            }

                            isAvailable = Availability.Available;
                            firmware = infos.ControllerSoftwareVersion;
                            validity = toolCheck?.ValidType ?? ValidTypeEnum.Unknown;
                            lastSuccessfulCheck = DateTime.Now;
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, ex.Message);
                            if (notConfiguredChecks.ContainsKey(connection))
                            {
                                lastSuccessfulCheck = notConfiguredChecks[connection].Timestamp;
                                validity = notConfiguredChecks[connection].CheckItem.ValidType;
                                firmware = notConfiguredChecks[connection].ControllerInfo.ControllerSoftwareVersion;
                            }
                        }
                        finally
                        {
                            checkMutex.Release();
                        }
                    }
                    break;
                case EquipmentType.Scanner:
                    try
                    {
                        isConfigured = scanners != null && scanners.Any(c => c.Hostname == connection.Hostname && c.Port == connection.Port);
                        bool connected = false;
                        if (isConfigured)
                        {
                            connected = deviceStatusConsumer.GetDeviceAvailabilityAsync("lanScanner", JObject.FromObject(new
                            {
                                lanScanner = new
                                {
                                    ip = connection.Hostname,
                                    port = connection.Port
                                }
                            }), ct).Result ?? false;
                        }
                        else
                            connected = ConnectionHelper.TryToEstablishConnection(connection.Hostname, connection.Port, logger, ct);
                        if (connected)
                        {
                            isAvailable = Availability.Available;
                            validity = ValidTypeEnum.Unknown;
                            lastSuccessfulCheck = DateTime.Now;
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, ex.Message);
                    }
                    break;
                case EquipmentType.ModbusIO:
                    try
                    {
                        isConfigured = ioDevices != null && ioDevices.Any(c => c.Hostname == connection.Hostname && c.Port == connection.Port);
                        bool connected = false;
                        if (isConfigured)
                        {
                            connected = deviceStatusConsumer.GetDeviceAvailabilityAsync("modbusDevice", JObject.FromObject(new
                            {
                                ip = connection.Hostname,
                                port = connection.Port
                            }), ct).Result ?? false;
                        }
                        else
                            connected = ConnectionHelper.TryToEstablishConnection(connection.Hostname, connection.Port, logger, ct);
                        if (connected)
                        {
                            isAvailable = Availability.Available;
                            validity = ValidTypeEnum.Unknown;
                            lastSuccessfulCheck = DateTime.Now;
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, ex.Message);
                    }
                    break;
                case EquipmentType.Printer:
                    try
                    {
                        isConfigured = printers != null && printers.Any(c => c.Hostname == connection.Hostname && c.Port == connection.Port);
                        bool connected = false;
                        if (isConfigured)
                        {
                            connected = deviceStatusConsumer.GetDeviceAvailabilityAsync("zplPrinter", JObject.FromObject(new
                            {
                                ip = connection.Hostname,
                                port = connection.Port
                            }), ct).Result ?? false;
                        }
                        else
                            connected = ConnectionHelper.TryToEstablishConnection(connection.Hostname, connection.Port, logger, ct);
                        if (connected)
                        {
                            isAvailable = Availability.Available;
                            validity = ValidTypeEnum.Unknown;
                            lastSuccessfulCheck = DateTime.Now;
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, ex.Message);
                    }
                    break;
            }

            return new ToolConnectionCheckResult
            {
                Availability = isAvailable,
                Validity = validity,
                FirmwareVersion = firmware,
                IsConfigured = isConfigured,
                LastSuccesfullCheck = lastSuccessfulCheck
            };
        }

        public async Task<IDictionary<Guid, ToolConnectionCheckResult>> GetToolConnectionInfos()
        {
            var result = new Dictionary<Guid, ToolConnectionCheckResult>();

            var assets = await GetEntitiesHierarchy();
            var tasksToWait = new Dictionary<Guid, Task<ToolConnectionCheckResult>>();
            foreach (var asset in assets)
            {
                var id = asset.Parent.Id;

                var connectionJson = asset.Parent.Data["connection"];
                if (connectionJson.Type == JTokenType.Null)
                    continue;
                var host = connectionJson["hostname"].ToString();
                var port = connectionJson["port"].ToObject<int>();

                if (string.IsNullOrEmpty(host) || port <= 0)
                {
                    result[id] = new ToolConnectionCheckResult
                    {
                        Availability = Availability.Invalid,
                        IsConfigured = false,
                        Validity = ValidTypeEnum.Unknown
                    };

                    continue;
                }
                var connection = new ToolConnectionDetails
                {
                    Hostname = host,
                    Port = port,
                    Type = asset.Parent.Data["type"].ToObject<EquipmentType>(),
                    SubType = asset.Parent.Data["subType"].ToString()
                };
                tasksToWait[id] = CheckToolConnection(connection);
            }
            Task.WaitAll(tasksToWait.Values.ToArray());

            foreach (var id in tasksToWait.Keys)
            {
                result[id] = tasksToWait[id].Result;
            }

            return result;
        }

        private Task HandleCommunicationCommand(EventMessage command)
        {
            if (command.Header.Receivers.Any() &&
                !command.Header.Receivers.Contains(MessageReceivers.FirmwareCheckServiceService))
                return Task.CompletedTask;

            var delayTask = command.Header.Subject switch
            {
                ToolConnectionCheckAbortCommand => HandleToolConnectionCheckAbortCommand(command),
                ToolConnectionCheckCommand => HandleToolConnectionCheckCommand(command),
                _ => throw new Exception($"Unknown subject {command.Header.Subject}")
            };
            return Task.CompletedTask;
        }

        private Task HandleToolConnectionCheckAbortCommand(EventMessage command)
        {
            var abortData = command.Data.ToObject<ConnectionCheckIdData>();
            if (connectionCheckCancellations.ContainsKey(abortData.CheckId) &&
                !connectionCheckCancellations[abortData.CheckId].IsCancellationRequested)
            {
                logger.LogWarning($"Connection check {abortData.CheckId} cancelled");
                connectionCheckCancellations[abortData.CheckId].Cancel();
            }

            return Task.CompletedTask;
        }

        private async Task HandleToolConnectionCheckCommand(EventMessage command)
        {
            var referenceData = command.Data.ToObject<ConnectionCheckIdData>();

            await HandleCheckConnectionCommandInternal(referenceData.CheckId);
        }

        private async Task HandleCheckConnectionCommandInternal(string checkId)
        {
            checkCommandHandlerMutex.Wait();
            logger.LogInformation($"Starting connation check {checkId}");

            connectionCheckCancellations[checkId] = new();

            var ct = connectionCheckCancellations[checkId].Token;
            try
            {
                var assets = await GetEntitiesHierarchy();
                var tasksToWait = new List<Task>();
                foreach (var asset in assets)
                {
                    var id = asset.Parent.Id;

                    var connectionJson = asset.Parent.Data["connection"];
                    if (connectionJson.Type == JTokenType.Null)
                        continue;
                    var host = connectionJson["hostname"].ToString();
                    var port = connectionJson["port"].ToObject<int>();

                    if (string.IsNullOrEmpty(host) || port <= 0)
                    {
                        tasksToWait.Add(PublishToolConnectionCheckedEvent(id, new ToolConnectionCheckResult
                        {
                            Availability = Availability.Invalid,
                            IsConfigured = false,
                            Validity = ValidTypeEnum.Unknown
                        }, checkId, ct));

                        continue;
                    }
                    var connection = new ToolConnectionDetails
                    {
                        Hostname = host,
                        Port = port,
                        Type = asset.Parent.Data["type"].ToObject<EquipmentType>(),
                        SubType = asset.Parent.Data["subType"].ToString()
                    };
                    tasksToWait.Add(CheckToolConnection(connection, ct)
                        .ContinueWith(async checkResult =>
                        {
                            if (!checkResult.IsCanceled)
                                await PublishToolConnectionCheckedEvent(id, checkResult.Result, checkId, ct);
                        }));
                }

                Task.WaitAll(tasksToWait.ToArray());
                var isCancelled = connectionCheckCancellations[checkId].IsCancellationRequested;
                connectionCheckCancellations.Remove(checkId);

                await PublishConnectionCheckFinishedEvent(isCancelled == false, checkId);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Cancelled");
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
            }
            finally
            {
                checkCommandHandlerMutex.Release();
            }
        }

        private async Task PublishToolConnectionCheckedEvent(Guid id, ToolConnectionCheckResult connectionCheck,
            string checkId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var eventToSend = new EventMessage
            {
                Header = new MessageHeader
                {
                    Receivers = new[] { MessageReceivers.FrontEnd },
                    Sender = MessageReceivers.FirmwareCheckServiceService,
                    Subject = ToolConnectionCheckCommand
                },
                Data = JObject.FromObject(new ConnectionCheckEventData
                {
                    Id = id,
                    ConnectionCheck = connectionCheck,
                    CheckId = checkId
                })
            };
            await communicationProvider.PublishCommunicationEventAsync(eventToSend);
        }

        private async Task PublishConnectionCheckFinishedEvent(bool checkResult, string checkId)
        {
            var eventToSend = new EventMessage
            {
                Header = new MessageHeader
                {
                    Receivers = new[] { MessageReceivers.FrontEnd },
                    Sender = MessageReceivers.FirmwareCheckServiceService,
                    Subject = ToolConnectionCheckCommand
                },
                Data = JObject.FromObject(new ConnectionCheckFinishedData
                {
                    CheckId = checkId,
                    CheckResult = checkResult
                })
            };
            await communicationProvider.PublishCommunicationEventAsync(eventToSend);
        }

        protected virtual async Task<IEnumerable<EntityHierarchyEntry>> GetEntitiesHierarchy()
        {
            return await configConsumer.GetEntityHierarchyAsync(Guid.Empty, "equipment", "", CancellationToken.None);
        }

        protected virtual async Task<TighteningControllerInfos> GetTighteningControllerInfo(ToolConnectionDetails connection)
        {
            TighteningControllerInfos result = null;
            IOpenProtocolLayer openProtocolLayer = null;
            try
            {
                CancellationTokenSource cancelTokenSource = new CancellationTokenSource();
                CancellationToken cancellationToken = cancelTokenSource.Token;
                cancelTokenSource.CancelAfter(RequestTimout);

                var transportLayer = new TcpTransportLayer(connection.Hostname, connection.Port);
                var communicationLayer = new CommunicationLayer(transportLayer, Messages.StandardMessageFactory);
                openProtocolLayer = new OpenProtocolLayer.OpenProtocolLayer(communicationLayer)
                {
                    HighestCommunicationStartRevision = HighestCommunicationStartRevision
                };
                if (await openProtocolLayer.ConnectAsync(cancellationToken) == false)
                    throw new Exception($"Failed to connect to {connection.Hostname}:{connection.Port}");
                result = new TighteningControllerInfos()
                {
                    ControllerName = openProtocolLayer.ControllerInfo.ControllerName,
                    OpenProtocolVersion = openProtocolLayer.ControllerInfo.OpenProtocolVersion,
                    ControllerSoftwareVersion = openProtocolLayer.ControllerInfo.ControllerSoftwareVersion,
                    ControllerSerialNumber = openProtocolLayer.ControllerInfo.ControllerSerialNumber,
                    SystemType = openProtocolLayer.ControllerInfo.SystemType.HasValue
                        ? openProtocolLayer.ControllerInfo.SystemType.Value switch
                        {
                            MID0002Rev5.SystemTypeEnum.SystemTypeNotSet => "System type not set",
                            MID0002Rev5.SystemTypeEnum.PowerFocus4000 => "Power Focus 4000",
                            MID0002Rev5.SystemTypeEnum.PowerMacs4000 => "Power MACS 4000",
                            MID0002Rev5.SystemTypeEnum.PowerFocus6000 => "Power Focus 6000",
                            (MID0002Rev5.SystemTypeEnum)4 => "Micro Torque Focus 6000",
                            _ => throw new Exception(
                                $"Unknown system type: {openProtocolLayer.ControllerInfo.SystemType}")
                        }
                        : throw new Exception($"Not specified system type")
                };
            }
            catch (Exception)
            {
                throw new Exception($"Failed to get tightening controller info {connection.Hostname}:{connection.Port}");
            }
            finally
            {
                if (openProtocolLayer != null)
                {
                    await openProtocolLayer.DisconnectAsync(CancellationToken.None);
                    openProtocolLayer?.Dispose();
                }
            }

            return result;
        }
    }
}
