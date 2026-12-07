# Endpoint project

Default target: **GHI Electronics EPDomino24**. Press F5 to deploy and debug on the board over USB. Ctrl+F5 does a Native AOT release build.

## Avalonia display startup

`Program.cs` saves the parallel-panel timings with `DisplayController.SetSettings`, enables the Endpoint display, then starts `THERadioReceiver.Common.App` on `/dev/fb0` with `StartLinuxFbDev`. The display settings are persisted in `/config/display.json`.

The current display-only test sets `noInput = true` in `Program.cs`, disabling all Avalonia input, including touch, mouse and keyboard. The default Avalonia input backend uses the device's native `libinput.so.10`; investigate the libinput startup error before enabling input again.

## Network

The background network monitor uses the existing `/config/network.json` settings without overwriting them or embedding WLAN credentials in the application. DHCP must be enabled for both interfaces, and the WiFi section must already contain the SSID and credentials. Configure these on the device if they are missing; do not commit credentials to the repository. The specified IP addresses must be assigned by DHCP or reserved on the router.

Ethernet is attempted first. If it is unavailable, the monitor starts WiFi as a backup; it continues checking Ethernet and disables the WiFi interface it started once Ethernet reconnects. A successful Ethernet activation gets 15 seconds to obtain an address before WiFi is started. Failed activations are retried every 30 seconds; synchronous Endpoint driver calls may take additional time. Status and errors are written to the debug output. A connected interface does not guarantee DNS or relay reachability.

## System time

After a network connection is available, the monitor queries its IPv4 gateway on UDP port 123 for NTP time and sets the system clock with `/bin/date`. The gateway must provide NTP, and the application needs permission to set the clock. Failures are logged and retried every 30 seconds; after a successful synchronization, the clock is refreshed every six hours. The relay continues retrying while the clock is being synchronized, and HTTPS certificate verification remains enabled.

NTP is unauthenticated: use a trusted network and gateway. The synchronization changes the system clock, not the hardware RTC. If the gateway does not provide NTP or is unreachable, the clock is not corrected by this application.

## Switch target board

One `GHIElectronics.Endpoint.Pins` package covers every Endpoint board. To swap boards, just change the `EPDomino24` identifier in `Program.cs`. The `PackageReference` and the `using GHIElectronics.Endpoint.Pins;` line stay the same.

| Board | LED pin |
| --- | --- |
| EPDomino24 (default) | `EPDomino24.Gpio.Led` (PC0) |
| EPM815 (SOM alone) | `EPM815.Gpio.Pin.PC0` (no onboard LED; carrier-dependent) |

The runtime identifier (`linux-arm` for STM32, `linux-arm64` for Pi) is picked at F5 time by the extension from the connected board's architecture, so you do not set `<RuntimeIdentifier>` in the csproj.

## Raspberry Pi Zero 2 W

The Pi is not an Endpoint board, so it uses its own package instead of a `Pins.*` package:

```
dotnet add package GHIElectronics.Endpoint.Drivers.RaspberryPi --prerelease
```

The on-board ACT LED is on BCM GPIO 29 (active-LOW). The `Zero2W.Gpio.Driver` handles that pin, so the code is the same shape as on any Endpoint board:

```csharp
using System.Device.Gpio;
using GHIElectronics.Endpoint.Drivers.RaspberryPi;

using var gpio = new GpioController(new Zero2W.Gpio.Driver());
var ledPin = Zero2W.Gpio.Led;

gpio.OpenPin(ledPin, PinMode.Output);

while (true)
{
    gpio.Write(ledPin, PinValue.Low);   // LED on  (active-LOW)
    System.Threading.Thread.Sleep(500);
    gpio.Write(ledPin, PinValue.High);  // LED off
    System.Threading.Thread.Sleep(500);
}
```

Chip-neutral controllers (`I2cController`, `SpiController`, `PwmController`, ...) work on the Pi the same as on Endpoint boards.

## More samples

<https://github.com/ghi-electronics/endpoint-samples>
