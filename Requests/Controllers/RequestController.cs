using Microsoft.AspNetCore.Mvc;
using RequestAllServices;

namespace RequestAllControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class Drugs : ControllerBase
    {
        private readonly RequestService _requestService;

        public Drugs(RequestService requestService)
        {
            _requestService = requestService;
        }

        [HttpGet("new")]
        public IActionResult Get()
        {
            return Ok("Hello from the Drugs controller!");
        }

        [HttpGet("get-data")]
        public async Task<IActionResult> GetData([FromQuery] string name)
        {
            try
            {
                var data = await _requestService.GetDataAsync(name);
                return Ok(data);
            }
            catch (Exception ex)
            {
                // Log the exception (not implemented here)
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
