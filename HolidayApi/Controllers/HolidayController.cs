using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HolidayApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HolidayController : ControllerBase
    {

        [HttpGet]
        public async Task<IActionResult> GetHolidays(string date)
        {
            // Дозволяємо системі автоматично розуміти дату БЕЗ року і З роком
            string[] dateFormats = { "dd.MM", "d.M", "dd.MM.yyyy", "d.M.yyyy" };

            if (!DateTime.TryParseExact(date, dateFormats, null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
            {
                return BadRequest(new { error = "Неправильний формат. Використовуйте ДД.ММ (наприклад, 24.08)" });
            }

            string[] months = {
        "sichnia", "liutoho", "bereznia", "kvitnia", "travnia", "chervnia",
        "lypnia", "serpnia", "veresnia", "zhovtnia", "lystopada", "hrudnia"
    };

            string url = $"https://daytoday.ua/{parsedDate.Day}-{months[parsedDate.Month - 1]}/";

            try
            {
                HtmlWeb web = new HtmlWeb();
                var doc = await web.LoadFromWebAsync(url);
                var nodes = doc.DocumentNode.SelectNodes("//h3/a") ?? doc.DocumentNode.SelectNodes("//h2/a");

                if (nodes == null || nodes.Count == 0)
                {
                    return Ok(new { message = "На жаль, не вдалося знайти свята на цей день." });
                }

                var holidays = new List<string>();
                foreach (var node in nodes)
                {
                    string title = System.Net.WebUtility.HtmlDecode(node.InnerText.Trim());
                    if (!string.IsNullOrEmpty(title)) holidays.Add($"🔹 {title}");
                }

                
                string resultText = string.Join("\n\n", holidays.Take(7));

                return Ok(new { message = resultText });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Виникла помилка на сервері API: {ex.Message}" });
            }
        }
    }
}