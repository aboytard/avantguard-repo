using ConfigBackendService.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using System.Reflection;
using ToolCommunicationService.Services;

namespace ToolCommunicationService.Controllers
{
    [Authorize(Roles = "config-ui:configuration:edit")]
    [ApiController]
    [ServiceFilter(typeof(EntityOperationsExceptionFilterAttribute))]
    [Route("api/gettoolprograms")]
    [Obfuscation(Exclude = true)]
    public class GetToolProgramsController : ControllerBase
    {
        private readonly GetToolProgramsService getToolProgramsService;

        public GetToolProgramsController(GetToolProgramsService getToolProgramsService)
        {
            this.getToolProgramsService = getToolProgramsService;
        }

        [HttpPatch]
        [Route("{entityId:Guid}")]
        public async Task<IActionResult> UpdateToolPrograms(Guid entityId)
        {
            var result = await getToolProgramsService.UpdateToolPrograms(entityId);
            return result.Result ? Ok(result.Data) : CreateBadRequest(result.ErrorMessage);
        }

        [HttpGet]
        [Route("list/{ip}/{port}")]
        public async Task<IActionResult> GetToolPrograms(string ip, int port)
        {
            var result = await getToolProgramsService.GetToolPrograms(ip, port);
            return result.Result ? Ok(result.Data) : CreateBadRequest(result.ErrorMessage);
        }

        private IActionResult CreateBadRequest(string errorMessage)
        {
            var error = new JObject
            {
                ["error"] = errorMessage
            };
            return BadRequest(error);
        }
    }
}

