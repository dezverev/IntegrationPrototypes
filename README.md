# IntegrationPrototypes

A collection of integration prototypes for various smart home and IoT devices.

## Projects

### PhillipsHueLights

A .NET console application for controlling Philips Hue lights via the Hue Bridge API.

#### Requirements

- .NET 9.0 SDK
- Philips Hue Bridge on your local network
- Bridge IP address (default: 192.168.0.181 - configure in `appsettings.json`)

#### Building

```bash
cd src/PhillipsHueLights
dotnet build
```

#### Running

```bash
cd src/PhillipsHueLights
dotnet run -- <command> [options]
```

#### Usage

**Show help:**
```bash
dotnet run -- --help
```

**Setup (create username/API key):**
```bash
dotnet run -- setup
```
*Note: Press the button on your Philips Hue bridge when prompted, then press Enter.*

**Turn all lights ON:**
```bash
dotnet run -- on
```

**Turn all lights OFF:**
```bash
dotnet run -- off
```

**Show light status:**
```bash
dotnet run -- status
```

**Using command-line options:**
```bash
dotnet run -- on --username YOUR_USERNAME
dotnet run -- on --bridge-ip 192.168.1.100 --username YOUR_USERNAME
```

#### Configuration

Configuration is managed through the `appsettings.json` file:

1. Copy `appsettings.example.json` to `appsettings.json` (if it doesn't exist)
2. Update `BridgeIp` with your Hue Bridge IP address
3. After running `setup`, add the generated username to the `Username` field in `appsettings.json`

**Example `appsettings.json`:**
```json
{
  "BridgeIp": "192.168.0.181",
  "Username": "your-username-here"
}
```

**Note:** Command-line arguments (`--bridge-ip` and `--username`) override values in the config file.

#### Commands

- `on` - Turn all lights ON
- `off` - Turn all lights OFF
- `status` - Show status of all lights
- `setup` - Create a new username (press bridge button first)

#### Options

- `--bridge-ip <ip>` - Use specified bridge IP address (overrides config file)
- `--username <id>` - Use specified username/API key (overrides config file)
- `--help, -h` - Show help message