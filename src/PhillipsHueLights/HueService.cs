using System.Net.Http.Json;
using System.Text.Json;

namespace PhillipsHueLights;

public class HueService
{
    private readonly HttpClient _httpClient;
    private readonly string _bridgeIp;
    private string? _username;

    public HueService(string bridgeIp, string? username = null)
    {
        _bridgeIp = bridgeIp;
        _username = username;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri($"http://{bridgeIp}/api/")
        };
    }

    /// <summary>
    /// Creates a new username/API key. You must press the bridge button before calling this.
    /// </summary>
    public async Task<string?> CreateUsernameAsync(string appName = "DevelopmentApp", string deviceName = "PC")
    {
        try
        {
            var request = new
            {
                devicetype = $"{appName}#{deviceName}"
            };

            var response = await _httpClient.PostAsJsonAsync("", request);
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement[]>(content);

            if (result != null && result.Length > 0)
            {
                var firstResult = result[0];
                if (firstResult.TryGetProperty("success", out var success))
                {
                    if (success.TryGetProperty("username", out var username))
                    {
                        _username = username.GetString();
                        return _username;
                    }
                }
                else if (firstResult.TryGetProperty("error", out var error))
                {
                    var errorDescription = error.TryGetProperty("description", out var desc) 
                        ? desc.GetString() 
                        : "Unknown error";
                    throw new Exception($"Failed to create username: {errorDescription}");
                }
            }

            throw new Exception("Unexpected response from bridge");
        }
        catch (Exception ex)
        {
            throw new Exception($"Error creating username: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Sets the username/API key for authenticated requests
    /// </summary>
    public void SetUsername(string username)
    {
        _username = username;
    }

    /// <summary>
    /// Gets all lights from the bridge
    /// </summary>
    public async Task<Dictionary<string, HueLight>> GetLightsAsync()
    {
        if (string.IsNullOrEmpty(_username))
        {
            throw new InvalidOperationException("Username must be set before getting lights. Call SetUsername() or CreateUsernameAsync() first.");
        }

        try
        {
            var response = await _httpClient.GetAsync($"{_username}/lights");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var lights = JsonSerializer.Deserialize<Dictionary<string, HueLight>>(content);

            return lights ?? new Dictionary<string, HueLight>();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error getting lights: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Turns a specific light on or off
    /// </summary>
    public async Task<bool> SetLightStateAsync(string lightId, bool on)
    {
        if (string.IsNullOrEmpty(_username))
        {
            throw new InvalidOperationException("Username must be set before controlling lights.");
        }

        try
        {
            var state = new { on = on };
            var response = await _httpClient.PutAsJsonAsync($"{_username}/lights/{lightId}/state", state);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement[]>(content);

            if (result != null && result.Length > 0)
            {
                var firstResult = result[0];
                if (firstResult.TryGetProperty("success", out _))
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error setting light state: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Turns all lights on or off
    /// </summary>
    public async Task<Dictionary<string, bool>> SetAllLightsStateAsync(bool on)
    {
        var lights = await GetLightsAsync();
        var results = new Dictionary<string, bool>();

        foreach (var light in lights)
        {
            try
            {
                var success = await SetLightStateAsync(light.Key, on);
                results[light.Key] = success;
            }
            catch
            {
                results[light.Key] = false;
            }
        }

        return results;
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

public class HueLight
{
    public string? Name { get; set; }
    public HueLightState? State { get; set; }
    public string? Type { get; set; }
    public string? ModelId { get; set; }
    public string? ManufacturerName { get; set; }
    public string? ProductName { get; set; }
}

public class HueLightState
{
    public bool On { get; set; }
    public int? Bri { get; set; }
    public int? Hue { get; set; }
    public int? Sat { get; set; }
    public double[]? Xy { get; set; }
    public int? Ct { get; set; }
    public string? Alert { get; set; }
    public string? Effect { get; set; }
    public string? Colormode { get; set; }
    public bool? Reachable { get; set; }
}
