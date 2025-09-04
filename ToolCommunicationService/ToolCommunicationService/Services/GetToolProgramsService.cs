using AMPServiceLib;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardConfigurationModel.Equipment;
using AvantguardConfigurationModel.HelpFunctions;
using AvantguardServiceInterfaces.DataStructures.OperationResult;
using ConfigManagementServiceInterfaces.ConfigEntityManagement;
using MessageLibrary;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using OpenProtocolFramework.LayerImplementations.CommunicationLayer;
using OpenProtocolFramework.LayerImplementations.TransportLayer;
using OpenProtocolFramework.LayerInterfaces.OpenProtocolLayer;
using OPTighteningControllerLib.Helper;
using ServiceInterfaces.SharedData.TighteningControl;
using SingleEntityOperationLib;
using System;
using static AvantguardConfigurationModel.Equipment.ScrewdriverEquipmentConfig;

namespace ToolCommunicationService.Services
{
    public class GetToolProgramsService
    {
        //  OpenProtocol header =[1-4 length][5-8 MID][9-11 revision][12 No ack flag][13-14 Station ID][15-16 Spindel ID][17-18 Sequence number][19 number of message parts][21-length data field]
        protected ILogger logger = Logging.Factory.CreateLogger<GetToolProgramsService>();

        protected int ReadTimeout { get; set; }

        protected int HighestCommunicationStartRevision { get; set; }

        protected ConfigEntityManagementConsumer ConfigManagementConsumer { get; set; }

        protected IDictionary<string, TighteningControlConsumer> TighteningConsumers { get; set; }

        protected SingleEntityOperationHelper SingleEntityOperationHelper => new(ConfigManagementConsumer);

        public GetToolProgramsService(IConfiguration configuration)
        {
            ReadTimeout = configuration.GetValue<int>("readTimeout");
            HighestCommunicationStartRevision = configuration.GetValue<int>("highestCommunicationStartRevision");
        }

        public void Init(ConfigEntityManagementConsumer configConsumer,
            IDictionary<string, TighteningControlConsumer> tighteningConsumers)
        {
            ConfigManagementConsumer = configConsumer;
            TighteningConsumers = tighteningConsumers;
        }

        public async Task<OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>> UpdateToolPrograms(Guid entityId)
        {
            try
            {
                //get entity by id
                var entityWrapper = await SingleEntityOperationHelper.GetEntityAsync<ScrewdriverEquipmentConfig>(entityId);

                var controllerId = HelpFunctions.GetEquipmentUniqueString(entityWrapper.Entity);
                var (programs, errorOccured, errorMessage) = await GetToolProgramsImpl(entityWrapper.Entity.Connection, controllerId);

                if (errorOccured)
                {
                    return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>("tool.psets.error.timeout");
                }
                //modify entity
                var modifyResult = await SingleEntityOperationHelper.UpdateEntityAsync<ScrewdriverEquipmentConfig>(entityWrapper.IdVersion,
                    JObject.FromObject(new
                    {
                        availablePrograms = programs.Select(p => new ScrewdriverEquipmentAvailableProgram
                        {
                            AdditionalInfo = p
                        })
                    }),
                    SingleEntityOperationHelper.UpdateAction.Update);
                if (!modifyResult.Item1)
                    return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>("tool.psets.error.update");
                return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>(modifyResult.Item2.Entity.AvailablePrograms);
            }
            catch (Exception ex)
            {
                return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>(ex.Message);
            }
        }

        public async Task<OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>> GetToolPrograms(string ip, int port)
        {
            try
            {
                var equipmentConnection = new EquipmentConnection()
                {
                    Hostname = ip,
                    Port = port
                };
                var equipmentIndex = $"{ip}_{port}";
                var (programs, errorOccured, errorMessage) = await GetToolProgramsImpl(equipmentConnection, equipmentIndex);
                if (errorOccured)
                {
                    return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>("tool.psets.error.timeout");
                }
                else
                {
                    var availablePrograms = programs.Select(p => new ScrewdriverEquipmentAvailableProgram
                    {
                        AdditionalInfo = p
                    }).ToList();
                    return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>(availablePrograms);
                }
            }
            catch (Exception ex)
            {
                return new OperationResultWithData<List<ScrewdriverEquipmentAvailableProgram>>(ex.Message);
            }
        }

        private async Task<(IEnumerable<TighteningProgramInfo>,bool,string)> GetToolProgramsImpl(EquipmentConnection equipmentConnection, string controllerId)
        {
            IEnumerable<TighteningProgramInfo> programs;
            bool errorOccured;
            string errorMessage;
            if (TighteningConsumers.ContainsKey(controllerId))
            {
                (programs, errorOccured, errorMessage) = await TighteningConsumers[controllerId].GetTighteningProgramsAsync();
            }
            else
            {
                (programs, errorOccured, errorMessage) = await TalkToTool(equipmentConnection);
            }
            return (programs, errorOccured, errorMessage);
        }

        private async Task<(List<TighteningProgramInfo>, bool errorOccured, string errorMessage)> TalkToTool(EquipmentConnection connection)
        {
            var result = new List<TighteningProgramInfo>();
            string problemMessage = string.Empty;
            IOpenProtocolLayer openProtocolLayer = null;
            var problem = false;

            try
            {
                var cancellationTokenSource = new CancellationTokenSource();
                var cancellationToken = cancellationTokenSource.Token;
                cancellationTokenSource.CancelAfter(ReadTimeout);

                var transportLayer = new TcpTransportLayer(connection.Hostname, connection.Port);
                var communicationLayer = new CommunicationLayer(transportLayer, Messages.StandardMessageFactory);
                openProtocolLayer = new OpenProtocolLayer.OpenProtocolLayer(communicationLayer)
                {
                    HighestCommunicationStartRevision = HighestCommunicationStartRevision
                };
                var connected = await openProtocolLayer.ConnectAsync(cancellationToken);
                if (!connected)
                    throw new Exception("OpenProtocolLayer connection error");

                result = (await TighteningProgramHelper.GetTighteningProgramsAsync(openProtocolLayer, logger, cancellationToken)).ToList();
            }
            catch (Exception ex)
            {
                problem = true;
                problemMessage = ex.Message;
            }
            finally
            {
                if (openProtocolLayer != null)
                {
                    await openProtocolLayer.DisconnectAsync(CancellationToken.None);
                    openProtocolLayer?.Dispose();
                }
            }

            return (result, problem, problemMessage);
        }
    }
}
