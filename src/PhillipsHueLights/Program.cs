namespace PhillipsHueLights;

class Program
{
    private class AppConfig
    {
        public string BridgeIp { get; set; } = "192.168.0.181";
        public string Username { get; set; } = "";
    }

    static AppConfig LoadConfig()
    {
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
        
        if (File.Exists(configPath))
        {
            try
            {
                var json = File.ReadAllText(configPath);
                var config = System.Text.Json.JsonSerializer.Deserialize<AppConfig>(json);
                return config ?? new AppConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not load config file: {ex.Message}");
                Console.WriteLine("Using default configuration.");
            }
        }

        return new AppConfig();
    }

    static async Task Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "--help" || args[0] == "-h")
        {
            ShowUsage();
            return;
        }

        var config = LoadConfig();
        var command = args[0].ToLower();
        var bridgeIp = GetBridgeIp(args, config.BridgeIp);
        var username = GetUsername(args, config.Username);

        var hueService = new HueService(bridgeIp);

        try
        {
            // Handle setup command
            if (command == "setup")
            {
                await HandleSetup(hueService);
                return;
            }

            // For other commands, we need a username
            if (string.IsNullOrEmpty(username))
            {
                Console.WriteLine("Error: No username configured.");
                Console.WriteLine("Either set the Username in appsettings.json, use --username argument, or run 'setup' command first.");
                Console.WriteLine("Use --help for usage information.");
                Environment.ExitCode = 1;
                return;
            }

            hueService.SetUsername(username);

            // Execute the requested command
            switch (command)
            {
                case "on":
                    await TurnAllLightsOn(hueService);
                    break;
                case "off":
                    await TurnAllLightsOff(hueService);
                    break;
                case "status":
                    await ShowLightStatus(hueService);
                    break;
                default:
                    Console.WriteLine($"Error: Unknown command '{command}'");
                    Console.WriteLine("Use --help for usage information.");
                    Environment.ExitCode = 1;
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }
            Environment.ExitCode = 1;
        }
        finally
        {
            hueService.Dispose();
        }
    }

    static void ShowUsage()
    {
        Console.WriteLine("Philips Hue Light Control");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  hue-control <command> [options]");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  on              Turn all lights ON");
        Console.WriteLine("  off             Turn all lights OFF");
        Console.WriteLine("  status          Show status of all lights");
        Console.WriteLine("  setup           Create a new username (press bridge button first)");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --bridge-ip <ip> Use specified bridge IP address");
        Console.WriteLine("  --username <id>  Use specified username/API key");
        Console.WriteLine("  --help, -h       Show this help message");
        Console.WriteLine();
        Console.WriteLine("Configuration:");
        Console.WriteLine("  Settings can be configured in appsettings.json file.");
        Console.WriteLine("  Command-line arguments override config file values.");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  hue-control on");
        Console.WriteLine("  hue-control off");
        Console.WriteLine("  hue-control status");
        Console.WriteLine("  hue-control setup");
        Console.WriteLine("  hue-control on --username YOUR_USERNAME");
    }

    static string GetBridgeIp(string[] args, string defaultIp)
    {
        // Check for --bridge-ip argument
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--bridge-ip" || args[i] == "-b")
            {
                return args[i + 1];
            }
        }

        return defaultIp;
    }

    static string? GetUsername(string[] args, string defaultUsername)
    {
        // Check for --username argument
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--username" || args[i] == "-u")
            {
                return args[i + 1];
            }
        }

        // Fall back to config file value
        return string.IsNullOrEmpty(defaultUsername) ? null : defaultUsername;
    }

    static async Task HandleSetup(HueService hueService)
    {
        Console.WriteLine("Setting up Philips Hue bridge connection...");
        Console.WriteLine("IMPORTANT: Press the button on your Philips Hue bridge NOW, then press Enter.");
        Console.ReadLine();

        try
        {
            var newUsername = await hueService.CreateUsernameAsync();
            if (newUsername != null)
            {
                Console.WriteLine($"Successfully created username: {newUsername}");
                Console.WriteLine($"Add this to the Username field in appsettings.json or use --username {newUsername}");
            }
            else
            {
                Console.WriteLine("Failed to create username. Make sure you pressed the bridge button.");
                Environment.ExitCode = 1;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during setup: {ex.Message}");
            Environment.ExitCode = 1;
        }
    }

    static async Task TurnAllLightsOn(HueService hueService)
    {
        var lights = await hueService.GetLightsAsync();
        
        if (lights.Count == 0)
        {
            Console.WriteLine("No lights found on the bridge.");
            return;
        }

        Console.WriteLine("Turning all lights ON...");
        var results = await hueService.SetAllLightsStateAsync(true);

        int successCount = 0;
        foreach (var result in results)
        {
            var lightName = lights[result.Key].Name ?? result.Key;
            if (result.Value)
            {
                Console.WriteLine($"  ✓ {lightName} - ON");
                successCount++;
            }
            else
            {
                Console.WriteLine($"  ✗ {lightName} - Failed");
            }
        }

        Console.WriteLine($"Successfully turned on {successCount} of {results.Count} light(s).");
    }

    static async Task TurnAllLightsOff(HueService hueService)
    {
        var lights = await hueService.GetLightsAsync();
        
        if (lights.Count == 0)
        {
            Console.WriteLine("No lights found on the bridge.");
            return;
        }

        Console.WriteLine("Turning all lights OFF...");
        var results = await hueService.SetAllLightsStateAsync(false);

        int successCount = 0;
        foreach (var result in results)
        {
            var lightName = lights[result.Key].Name ?? result.Key;
            if (result.Value)
            {
                Console.WriteLine($"  ✓ {lightName} - OFF");
                successCount++;
            }
            else
            {
                Console.WriteLine($"  ✗ {lightName} - Failed");
            }
        }

        Console.WriteLine($"Successfully turned off {successCount} of {results.Count} light(s).");
    }

    static async Task ShowLightStatus(HueService hueService)
    {
        var lights = await hueService.GetLightsAsync();

        if (lights.Count == 0)
        {
            Console.WriteLine("No lights found on the bridge.");
            return;
        }

        Console.WriteLine($"Found {lights.Count} light(s):");
        foreach (var light in lights)
        {
            var state = light.Value.State?.On == true ? "ON" : "OFF";
            var brightness = light.Value.State?.Bri ?? 0;
            var reachable = light.Value.State?.Reachable == true ? "Reachable" : "Unreachable";
            Console.WriteLine($"  - {light.Value.Name} (ID: {light.Key})");
            Console.WriteLine($"    State: {state}, Brightness: {brightness}, {reachable}");
        }
    }
}
