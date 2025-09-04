using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Reflection;

namespace ToolCalibrationCheckService.Controller
{
    [ApiController]
    [Route("api/tool-maintenance/")]
    [Obfuscation(Exclude = true)]
    public class ToolCalibrationController : ControllerBase
    {
        private ToolCalibrationService _toolCalibrationService;

        public ToolCalibrationController(ToolCalibrationService toolCalibrationService)
        {
            _toolCalibrationService = toolCalibrationService;
        }

        [HttpPost]
        [Route("check/start/{equipmentIndex}")]
        [Authorize(Roles = "operator-guidance:maintenance:tool_check")]
        [SwaggerOperation(Summary = "Start the tool Check operation")]
        public async Task<IActionResult> StartToolCheck([FromBody] ToolCalibrationInfos calibrationInfos, string equipmentIndex)
        {
            try
            {
                await _toolCalibrationService.StartCheck(calibrationInfos, equipmentIndex);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost]
        [Route("check/stop/{equipmentIndex}")]
        [Authorize(Roles = "operator-guidance:maintenance:tool_check")]
        [SwaggerOperation(Summary = "Stop the tool Check operation")]
        public async Task<IActionResult> StopToolCheck(string equipmentIndex)
        {
            try
            {
                await _toolCalibrationService.StopCheck(equipmentIndex);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        [Route("status/{equipmentIndex}")]
        [SwaggerOperation(Summary = "Get the status of an equipment")]
        public IActionResult GetToolCheckStatus(string equipmentIndex)
        {
            try
            {
                var status = _toolCalibrationService.GetCalibrationStatus(equipmentIndex);
                return Ok(status);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
