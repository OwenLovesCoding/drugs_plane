// Controllers/DrugsController.cs
using Microsoft.AspNetCore.Mvc;
using RequestAllServices;

[ApiController]
[Route("api/[controller]")]
public class DrugsController : ControllerBase
{
    private readonly RequestService _requestService;

    public DrugsController(RequestService requestService)
    {
        _requestService = requestService;
    }

    // Step 1: GET /api/drugs/suggestions?value=morph
    // Returns: ["morphine", "morphia", "morphines"]
    [HttpGet("suggestions")]
    public async Task<IActionResult> GetSuggestions([FromQuery] string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return BadRequest(new { error = "value is required" });

        var suggestions = await _requestService.GetSuggestionsAsync(value);
        return Ok(suggestions);
    }

    // Step 2: GET /api/drugs/search?names=morphine&names=morphia&names=morphines
    // Returns: { "0": "{drugGroup...}", "1": "{drugGroup...}" }
    [HttpGet("search")]
    public async Task<IActionResult> GetDrugs([FromQuery] List<string> names)
    {
        if (names == null || names.Count == 0)
            return BadRequest(new { error = "At least one name is required" });

        var drugs = await _requestService.GetDrugDataAsync(names);
        return Ok(drugs);
    }

    // Convenience: GET /api/drugs/query?value=morph
    // Does BOTH steps in one call — suggestions + drug data
    [HttpGet("query")]
    public async Task<IActionResult> Query([FromQuery] string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return BadRequest(new { error = "value is required" });

        var suggestions = await _requestService.GetSuggestionsAsync(value);

        if (suggestions.Count == 0)
            return Ok(new { suggestions = new List<string>(), drugs = new { } });

        var drugs = await _requestService.GetDrugDataAsync(suggestions);

        return Ok(new { suggestions, drugs });
    }
}
