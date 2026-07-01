using System.ComponentModel;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace ExternalApiServer.Tools;

[McpServerToolType]
public class WeatherTools(HttpClient http)
{
    private static readonly Dictionary<string, (double Lat, double Lon)> KnownCities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["istanbul"]   = (41.0082, 28.9784),
        ["ankara"]     = (39.9334, 32.8597),
        ["izmir"]      = (38.4189, 27.1287),
        ["bursa"]      = (40.1826, 29.0665),
        ["antalya"]    = (36.8969, 30.7133),
        ["konya"]      = (37.8715, 32.4846),
        ["adana"]      = (37.0000, 35.3213),
        ["trabzon"]    = (41.0015, 39.7178),
        ["eskisehir"]  = (39.7767, 30.5206),
        ["london"]     = (51.5074, -0.1278),
        ["paris"]      = (48.8566, 2.3522),
        ["berlin"]     = (52.5200, 13.4050),
        ["new york"]   = (40.7128, -74.0060),
        ["tokyo"]      = (35.6762, 139.6503),
        ["sydney"]     = (-33.8688, 151.2093),
        ["dubai"]      = (25.2048, 55.2708),
    };

    [McpServerTool, Description(
        "Returns the current weather conditions for a given city. " +
        "Uses the Open-Meteo API (free, no API key required). " +
        "Supported cities: Istanbul, Ankara, Izmir, Bursa, Antalya, Konya, Adana, Trabzon, Eskisehir, London, Paris, Berlin, New York, Tokyo, Sydney, Dubai")]
    public async Task<string> GetCurrentWeather(
        [Description("City name")] string city)
    {
        if (!KnownCities.TryGetValue(city.Trim(), out var coords))
            return $"City '{city}' not recognised. Supported cities: {string.Join(", ", KnownCities.Keys)}";

        var url = $"https://api.open-meteo.com/v1/forecast" +
                  $"?latitude={coords.Lat}&longitude={coords.Lon}" +
                  $"&current=temperature_2m,relative_humidity_2m,wind_speed_10m,weather_code,apparent_temperature" +
                  $"&wind_speed_unit=kmh&timezone=auto";

        try
        {
            var response = await http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var current = doc.RootElement.GetProperty("current");

            var temp = current.GetProperty("temperature_2m").GetDouble();
            var feelsLike = current.GetProperty("apparent_temperature").GetDouble();
            var humidity = current.GetProperty("relative_humidity_2m").GetInt32();
            var windSpeed = current.GetProperty("wind_speed_10m").GetDouble();
            var weatherCode = current.GetProperty("weather_code").GetInt32();
            var timezone = doc.RootElement.GetProperty("timezone").GetString();

            return $"""
                === CURRENT WEATHER: {city.ToUpperInvariant()} ===
                Temperature   : {temp:F1} °C (Feels like: {feelsLike:F1} °C)
                Humidity      : {humidity}%
                Wind Speed    : {windSpeed:F1} km/h
                Condition     : {GetWeatherDescription(weatherCode)}
                Timezone      : {timezone}
                Coordinates   : {coords.Lat}°N, {coords.Lon}°E
                Data Source   : Open-Meteo API (api.open-meteo.com)
                """;
        }
        catch (Exception ex)
        {
            return $"Failed to retrieve weather data: {ex.Message}";
        }
    }

    [McpServerTool, Description(
        "Returns a multi-day weather forecast for a given city (up to 7 days). " +
        "Shows min/max temperature and precipitation for each day.")]
    public async Task<string> GetWeatherForecast(
        [Description("City name")] string city,
        [Description("Number of days to forecast (1-7, default 5)")] int days = 5)
    {
        if (!KnownCities.TryGetValue(city.Trim(), out var coords))
            return $"City '{city}' not recognised.";

        days = Math.Clamp(days, 1, 7);

        var url = $"https://api.open-meteo.com/v1/forecast" +
                  $"?latitude={coords.Lat}&longitude={coords.Lon}" +
                  $"&daily=temperature_2m_max,temperature_2m_min,precipitation_sum,weather_code" +
                  $"&timezone=auto&forecast_days={days}";

        try
        {
            var response = await http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var daily = doc.RootElement.GetProperty("daily");

            var dates = daily.GetProperty("time").EnumerateArray().Select(e => e.GetString()).ToList();
            var maxTemps = daily.GetProperty("temperature_2m_max").EnumerateArray().Select(e => e.GetDouble()).ToList();
            var minTemps = daily.GetProperty("temperature_2m_min").EnumerateArray().Select(e => e.GetDouble()).ToList();
            var precip = daily.GetProperty("precipitation_sum").EnumerateArray().Select(e => e.GetDouble()).ToList();
            var codes = daily.GetProperty("weather_code").EnumerateArray().Select(e => e.GetInt32()).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"=== {city.ToUpperInvariant()} — {days}-DAY FORECAST ===\n");
            for (int i = 0; i < dates.Count; i++)
            {
                sb.AppendLine($"  {dates[i]}  {GetWeatherDescription(codes[i])}");
                sb.AppendLine($"    Temperature  : {minTemps[i]:F1}°C — {maxTemps[i]:F1}°C");
                sb.AppendLine($"    Precipitation: {precip[i]:F1} mm");
                sb.AppendLine();
            }
            sb.AppendLine("Data Source: Open-Meteo API (api.open-meteo.com)");
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"Failed to retrieve forecast data: {ex.Message}";
        }
    }

    private static string GetWeatherDescription(int code) => code switch
    {
        0 => "Clear Sky",
        1 or 2 or 3 => "Partly Cloudy",
        45 or 48 => "Foggy",
        51 or 53 or 55 => "Drizzle",
        61 or 63 or 65 => "Rainy",
        71 or 73 or 75 => "Snowy",
        80 or 81 or 82 => "Showers",
        95 => "Thunderstorm",
        96 or 99 => "Hailstorm",
        _ => $"Code: {code}"
    };
}
