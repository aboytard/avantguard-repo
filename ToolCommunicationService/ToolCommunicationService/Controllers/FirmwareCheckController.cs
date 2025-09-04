using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Net;
using System.Reflection;
using ToolCommunicationService.DataTypes;
using ToolCommunicationService.Services;

namespace ToolCommunicationService.Controllers
{
    [ApiController]
    [Route("api/firmware-check")]
    [Obfuscation(Exclude = true)]
    public class FirmwareCheckController : ControllerBase
    {
        private StorageService storageService;
        private ConnectionCheckService connectionCheckService;
        public FirmwareCheckController(StorageService storageService, ConnectionCheckService connectionCheckService)
        {
            this.storageService = storageService;
            this.connectionCheckService = connectionCheckService;
        }

        [HttpGet]
        [Route("{controllerId}")]
        [Produces("application/json")]
        [ProducesResponseType(typeof(ControllerFWCheckResult), (int)HttpStatusCode.OK)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Provides result of FW version check for control by its Id")]
        public IActionResult CheckVersion(string controllerId)
        {
            try
            {
                // TODO if invalid send too OP service PreventTighteningRequest

                var checkResult = storageService.GetControllerFWCheck(controllerId);
                if (checkResult != null)
                    return Ok(checkResult);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Produces("application/json")]
        [ProducesResponseType(typeof(ControllerFWCheckResultList), (int)HttpStatusCode.OK)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Provides results of FW version check for all known controls")]
        public IActionResult CheckVersion()
        {
            try
            {
                var checkResult = storageService.GetCheckedControllers();
                if (checkResult != null)
                    return Ok(checkResult);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Route("tool-connection-queury")]
        [Produces("application/json")]
        [ProducesResponseType(typeof(ToolConnectionCheckResult), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Checks if tool connection is available and version is supported")]
        public async Task<IActionResult> GetToolConnectionInfoFromQueury([FromQuery] ToolConnectionDetails connectionDetails)
        {
            try
            {
                return Ok(await connectionCheckService.CheckToolConnection(connectionDetails));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Route("tool-connection-infos")]
        [Produces("application/json")]
        [ProducesResponseType(typeof(IDictionary<Guid, ToolConnectionCheckResult>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Returns all tools availability info")]
        public async Task<IActionResult> GetToolConnectionInfos()
        {
            try
            {
                return Ok(await connectionCheckService.GetToolConnectionInfos());
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Route("firmware")]
        [ProducesResponseType(typeof(FirmwareVersionList), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Returns list of currently supported firmware")]
        public async Task<IActionResult> GetFirmwareList()
        {
            try
            {
                var list = await storageService.GetFirmwareList();
                return Ok(list.FirmwareList);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Route("firmwares/{systemTypeValue}")]
        [ProducesResponseType(typeof(IEnumerable<ControllerVersionItem>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Returns list of currently supported firmware for a systemTypeValue")]
        public async Task<IActionResult> GetAvailableFirmwareList(int systemTypeValue)
        {
            try
            {
                var list = await storageService.GetAvailableFirmwareList(systemTypeValue);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut]
        [Route("firmware")]
        [ProducesResponseType((int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.BadRequest)]
        [SwaggerOperation(Summary = "Updates list of currently supported firmware")]
        public async Task<IActionResult> UpdateFirmware(FirmwareVersionList firmwareList)
        {
            try
            {
                await storageService.UpdateFirmware(firmwareList);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }


    }
}
