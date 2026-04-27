using System.Text;
using System.Text.Json;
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

    [HttpGet("report")]
    public async Task<IActionResult> GetDrugReport([FromQuery] string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return BadRequest(new { error = "Search value is required" });

        // 1. Fetch the data using your existing logic
        var suggestions = await _requestService.GetSuggestionsAsync(value);
        if (suggestions.Count == 0)
            return NotFound("No drugs found to generate a report.");

        var drugs = await _requestService.GetDrugDataAsync(suggestions);

        // 2. Parse the drug data from the JSON structure
        var drugList = new List<DrugEntry>();
        var seenRxcuis = new HashSet<string>(); // dedupe across suggestions

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(drugs));
        // Navigate through the nested structure

        // drugs is { "0": "{...json string...}", "1": "{...}", ... }
        foreach (var entry in jsonElement.EnumerateObject())
        {
            // Each value is a raw JSON string — parse it
            var innerJson = entry.Value.GetString();
            if (string.IsNullOrEmpty(innerJson))
                continue;

            var drugGroup = JsonSerializer.Deserialize<JsonElement>(innerJson);

            if (
                drugGroup.TryGetProperty("drugGroup", out var dg)
                && dg.TryGetProperty("conceptGroup", out var conceptGroups)
            )
            {
                foreach (var group in conceptGroups.EnumerateArray())
                {
                    if (!group.TryGetProperty("conceptProperties", out var properties))
                        continue;

                    foreach (var prop in properties.EnumerateArray())
                    {
                        var rxcui = prop.TryGetProperty("rxcui", out var r)
                            ? r.GetString()!
                            : "N/A";

                        // Skip duplicates (all 4 suggestions return the same drugs)
                        if (!seenRxcuis.Add(rxcui))
                            continue;

                        drugList.Add(
                            new DrugEntry
                            {
                                Rxcui = rxcui,
                                Name = prop.TryGetProperty("name", out var name)
                                    ? name.GetString()!
                                    : "N/A",
                                Synonym = prop.TryGetProperty("synonym", out var synonym)
                                    ? synonym.GetString()!
                                    : "N/A",
                                Tty = prop.TryGetProperty("tty", out var tty)
                                    ? tty.GetString()!
                                    : "N/A",
                                Language = prop.TryGetProperty("language", out var lang)
                                    ? lang.GetString()!
                                    : "N/A",
                                Suppress = prop.TryGetProperty("suppress", out var suppress)
                                    ? suppress.GetString()!
                                    : "N/A",
                                Umlscui = prop.TryGetProperty("umlscui", out var umlscui)
                                    ? umlscui.GetString()!
                                    : "N/A",
                            }
                        );
                    }
                }
            }
        }

        // 3. Build the HTML string
        var htmlBuilder = new StringBuilder();
        htmlBuilder.Append(
            @"<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>Drug Information Report</title>
    <style>
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }
        
        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            padding: 20px;
            line-height: 1.6;
        }
        
        .container {
            max-width: 1200px;
            margin: 0 auto;
            background: white;
            border-radius: 15px;
            box-shadow: 0 20px 40px rgba(0,0,0,0.1);
            overflow: hidden;
        }
        
        .header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 30px;
            text-align: center;
        }
        
        .header h1 {
            font-size: 2.5em;
            margin-bottom: 10px;
            text-shadow: 2px 2px 4px rgba(0,0,0,0.2);
        }
        
        .header .search-term {
            background: rgba(255,255,255,0.2);
            padding: 5px 15px;
            border-radius: 20px;
            display: inline-block;
            margin-top: 10px;
        }
        
        .header .date {
            font-size: 0.9em;
            opacity: 0.9;
            margin-top: 10px;
        }
        
        .stats-bar {
            background: #f8f9fa;
            padding: 20px;
            display: flex;
            justify-content: space-around;
            border-bottom: 1px solid #e9ecef;
            flex-wrap: wrap;
        }
        
        .stat-item {
            text-align: center;
            padding: 10px;
        }
        
        .stat-number {
            font-size: 2em;
            font-weight: bold;
            color: #667eea;
        }
        
        .stat-label {
            color: #6c757d;
            font-size: 0.9em;
        }
        
        .content {
            padding: 30px;
        }
        
        .drug-card {
            background: white;
            border: 1px solid #e9ecef;
            border-radius: 10px;
            padding: 20px;
            margin-bottom: 20px;
            transition: transform 0.3s ease, box-shadow 0.3s ease;
            position: relative;
            overflow: hidden;
        }
        
        .drug-card:hover {
            transform: translateY(-5px);
            box-shadow: 0 10px 20px rgba(0,0,0,0.1);
        }
        
        .drug-card::before {
            content: '';
            position: absolute;
            top: 0;
            left: 0;
            width: 4px;
            height: 100%;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
        }
        
        .drug-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 15px;
            padding-bottom: 10px;
            border-bottom: 1px solid #e9ecef;
            flex-wrap: wrap;
            gap: 10px;
        }
        
        .drug-title {
            font-size: 1.1em;
            font-weight: bold;
            color: #2c3e50;
            flex: 1;
            min-width: 200px;
        }
        
        .drug-badges {
            display: flex;
            gap: 5px;
            flex-wrap: wrap;
        }
        
        .drug-details {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 15px;
            margin-top: 15px;
        }
        
        .detail-item {
            display: flex;
            flex-direction: column;
        }
        
        .detail-label {
            font-weight: 600;
            color: #6c757d;
            font-size: 0.85em;
            margin-bottom: 5px;
        }
        
        .detail-value {
            color: #495057;
            padding: 8px 12px;
            background: #f8f9fa;
            border-radius: 5px;
            border: 1px solid #e9ecef;
            word-break: break-word;
        }
        
        .badge {
            display: inline-block;
            padding: 4px 12px;
            border-radius: 12px;
            font-size: 0.75em;
            font-weight: 600;
        }
        
        .badge-primary {
            background: #cce5ff;
            color: #004085;
        }
        
        .badge-success {
            background: #d4edda;
            color: #155724;
        }
        
        .badge-info {
            background: #d1ecf1;
            color: #0c5460;
        }
        
        .badge-warning {
            background: #fff3cd;
            color: #856404;
        }
        
        .footer {
            background: #f8f9fa;
            padding: 20px;
            text-align: center;
            color: #6c757d;
            border-top: 1px solid #e9ecef;
        }
        
        .no-results {
            text-align: center;
            padding: 50px;
            color: #6c757d;
            font-size: 1.2em;
        }
        
        @media (max-width: 768px) {
            .drug-details {
                grid-template-columns: 1fr;
            }
            
            .stats-bar {
                flex-direction: column;
            }
            
            .header h1 {
                font-size: 1.8em;
            }
            
            .content {
                padding: 15px;
            }
        }
        
        @media print {
            body {
                background: white;
            }
            
            .container {
                box-shadow: none;
            }
            
            .drug-card:hover {
                transform: none;
                box-shadow: none;
            }
        }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>💊 Drug Information Report</h1>
            <div class='search-term'>Search: <strong>"
                + System.Net.WebUtility.HtmlEncode(value)
                + @"</strong></div>
            <div class='date'>Generated on: "
                + DateTime.Now.ToString("f")
                + @"</div>
        </div>
        
        <div class='stats-bar'>
            <div class='stat-item'>
                <div class='stat-number'>"
                + drugList.Count
                + @"</div>
                <div class='stat-label'>Total Drugs Found</div>
            </div>
            <div class='stat-item'>
                <div class='stat-number'>"
                + drugList.Where(d => d.Synonym?.Length > 0).Count()
                + @"</div>
                <div class='stat-label'>With Synonyms</div>
            </div>
            <div class='stat-item'>
                <div class='stat-number'>"
                + drugList.Select(d => d.Tty).Distinct().Count()
                + @"</div>
                <div class='stat-label'>Unique Types</div>
            </div>
        </div>
        
        <div class='content'>"
        );

        if (drugList.Count > 0)
        {
            foreach (var drug in drugList)
            {
                htmlBuilder.Append(
                    @"
            <div class='drug-card'>
                <div class='drug-header'>
                    <div class='drug-title'>🔬 "
                        + System.Net.WebUtility.HtmlEncode(drug.Name)
                        + @"</div>
                    <div class='drug-badges'>
                        <span class='badge badge-primary'>"
                        + System.Net.WebUtility.HtmlEncode(drug.Tty)
                        + @"</span>
                        <span class='badge badge-info'>"
                        + System.Net.WebUtility.HtmlEncode(drug.Language)
                        + @"</span>
                    </div>
                </div>
                <div class='drug-details'>
                    <div class='detail-item'>
                        <span class='detail-label'>RXCUI</span>
                        <span class='detail-value'>"
                        + System.Net.WebUtility.HtmlEncode(drug.Rxcui)
                        + @"</span>
                    </div>
                    <div class='detail-item'>
                        <span class='detail-label'>Type</span>
                        <span class='detail-value'>"
                        + System.Net.WebUtility.HtmlEncode(drug.Tty)
                        + @"</span>
                    </div>
                    <div class='detail-item'>
                        <span class='detail-label'>Language</span>
                        <span class='detail-value'>"
                        + System.Net.WebUtility.HtmlEncode(drug.Language)
                        + @"</span>
                    </div>"
                );

                if (!string.IsNullOrWhiteSpace(drug.Synonym))
                {
                    htmlBuilder.Append(
                        @"
                    <div class='detail-item'>
                        <span class='detail-label'>Synonym</span>
                        <span class='detail-value'>"
                            + System.Net.WebUtility.HtmlEncode(drug.Synonym)
                            + @"</span>
                    </div>"
                    );
                }

                if (!string.IsNullOrWhiteSpace(drug.Umlscui))
                {
                    htmlBuilder.Append(
                        @"
                    <div class='detail-item'>
                        <span class='detail-label'>UMLS CUI</span>
                        <span class='detail-value'>"
                            + System.Net.WebUtility.HtmlEncode(drug.Umlscui)
                            + @"</span>
                    </div>"
                    );
                }

                htmlBuilder.Append(
                    @"
                </div>
            </div>"
                );
            }
        }
        else
        {
            htmlBuilder.Append(
                @"<div class='no-results'>No drug information found for this search term.</div>"
            );
        }

        htmlBuilder.Append(
            @"
        </div>
        
        <div class='footer'>
            <p>📋 This report was automatically generated by Drug Information System</p>
            <p>© "
                + DateTime.Now.Year
                + @" - All information is for reference purposes only</p>
        </div>
    </div>
</body>
</html>"
        );

        string finalHtml = htmlBuilder.ToString();

        // Option A: View in Browser
        return Content(finalHtml, "text/html");

        // Option B: Download as File (use this instead)
        // var bytes = Encoding.UTF8.GetBytes(finalHtml);
        // return File(bytes, "text/html", $"Drug_Report_{value}_{DateTime.Now:yyyyMMdd}.html");
    }

    // Helper class for drug data
    public class DrugEntry
    {
        public string Rxcui { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Synonym { get; set; } = string.Empty;
        public string Tty { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string Suppress { get; set; } = string.Empty;
        public string Umlscui { get; set; } = string.Empty;
    }
}
