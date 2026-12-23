using System.ComponentModel;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Workbench.Infrastructure.Travel;

/// <summary>The weather agent's tool. OpenWeather's free forecast covers about five days.</summary>
public class OpenWeather(HttpClient http, string? apiKey, ILogger<OpenWeather> logger)
{
    [Description("Gets the weather forecast for a city, one line per day. Covers only the next five days.")]
    public async Task<string> GetForecast(
        [Description("City name in English, for example Lisbon")] string city,
        [Description("Two-letter country code, for example PT")] string countryCode,
        CancellationToken ct)
    {
        var place = Uri.EscapeDataString($"{city},{countryCode}");
        using var response = await http.GetAsync(
            $"https://api.openweathermap.org/data/2.5/forecast?q={place}&units=metric&appid={apiKey}", ct);

        // The model gets a short text instead of an exception, so it can say that the forecast is missing.
        if (response.StatusCode == HttpStatusCode.NotFound) return $"No forecast: {city} was not found.";
        if (!response.IsSuccessStatusCode)
        {
            // 401 means a missing or wrong key ("OpenWeather:ApiKey"), or a new key that is not active yet.
            logger.LogWarning("OpenWeather answered {Status}", (int)response.StatusCode);
            return "No forecast: the weather service is not available.";
        }

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var days = json.RootElement.GetProperty("list").EnumerateArray()
            .GroupBy(slot => slot.GetProperty("dt_txt").GetString()![..10])
            .Select(DescribeDay);
        return string.Join('\n', days);
    }

    // The service answers with a value for every third hour. One line per day is enough for the model.
    private static string DescribeDay(IGrouping<string, JsonElement> day)
    {
        var temperatures = day.Select(slot => slot.GetProperty("main").GetProperty("temp").GetDouble()).ToList();
        var weather = day
            .GroupBy(slot => slot.GetProperty("weather")[0].GetProperty("description").GetString())
            .MaxBy(group => group.Count())!.Key;
        // The weekday is included because the model often gets it wrong.
        var date = DateOnly.Parse(day.Key, CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture,
            $"{date:dddd yyyy-MM-dd}: {temperatures.Min():F0} to {temperatures.Max():F0} °C, mostly {weather}");
    }
}
