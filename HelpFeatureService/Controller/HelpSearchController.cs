using HelpFeatureService.Data;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace HelpFeatureService
{
    [ApiController]
    [Route("api/help/")]
    [Obfuscation(Exclude = true)]
    public class HelpSearchController : ControllerBase
    {
        private HelpService _helpSearchService;

        public HelpSearchController(HelpService helpSearchService)
        {
            _helpSearchService = helpSearchService;
        }

        [HttpPost("articles/search")]
        [Route("[controller]")]
        public async Task<IActionResult> SearchForArticle([FromBody] JObject body) // assume that I will have a Base64String Input
        {
            try
            {
                var searchRequest = body.ToObject<HelpSearchRequest>();
                return Ok(await _helpSearchService.SearchDocInfo(searchRequest));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
