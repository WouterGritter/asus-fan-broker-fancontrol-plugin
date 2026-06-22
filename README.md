# ASUS Fan Broker — FanControl plugin

A plugin for [Rem0o's FanControl](https://github.com/Rem0o/FanControl.Releases) that
surfaces your ASUS laptop's fans (RPM + control) and CPU temperature inside
FanControl, so you can drive them with FanControl's curves like any other sensor.

The plugin does no privileged work itself. It connects to the
**[asus-fan-broker](https://github.com/WouterGritter/asus-fan-broker)** service — a
small Windows service that runs as SYSTEM, owns `AsusWinIO64.dll`, and exposes fan
control over a named pipe — and forwards FanControl's reads and writes to it.

```
FanControl  ──IPlugin──►  FanControl.AsusFanBroker.dll  ──named pipe──►  asus-fan-broker (SYSTEM)  ──►  AsusWinIO64.dll
                              (this project)              \\.\pipe\asus-fan-broker
```

## Requirements

The **[asus-fan-broker](https://github.com/WouterGritter/asus-fan-broker)** service
must be installed and running in the background. The plugin connects to it on
startup; if the service isn't there, the plugin loads no sensors and reports a
connection error. Install it first via its MSI, then add this plugin.

## What it provides

For a system the service reports as having *N* fans:

- **Fan sensors** `ASUS Fan 1..N` — current RPM (read-only).
- **Controls** `ASUS Fan 1..N` — set duty 0–100%. A control value of 0 (and disabling
  the control) hands the fan back to the ASUS driver's automatic control.
- **Temp sensor** `ASUS CPU Temperature` — CPU temperature in °C.

The plugin holds a single pipe connection open for its lifetime. The service keys
exclusive ownership to that connection, so closing FanControl (or refreshing the
plugin) restores ASUS auto-control automatically.

## Building

Requires the .NET SDK (6.0+). The project targets `netstandard2.0`, which loads in
both the .NET Framework 4.8 and the .NET 8 builds of FanControl.

```sh
dotnet build -c Release
```

Output: `bin/Release/FanControl.AsusFanBroker.dll`.

## Installing

1. Install and start the **[asus-fan-broker](https://github.com/WouterGritter/asus-fan-broker)**
   service (its MSI registers and starts it automatically).
2. Copy `FanControl.AsusFanBroker.dll` into FanControl's `Plugins` folder.
3. Restart FanControl. The ASUS fans, controls, and CPU temperature appear as sensors.

Do **not** copy `lib/FanControl.Plugins.dll` — FanControl provides its own; the
plugin references it at compile time only (`Private=false`).

## Layout

| File | Purpose |
| --- | --- |
| `AsusFanBrokerPlugin.cs` | `IPlugin` entry point: Initialize → Load → Close |
| `BrokerClient.cs` | Named-pipe client for the asus-fan-broker service; JSON request/response, thread-safe |
| `MiniJson.cs` | Tiny dependency-free JSON reader for the service's responses |
| `AsusFanSensor.cs` | `IPluginSensor` — per-fan RPM |
| `AsusControlSensor.cs` | `IPluginControlSensor` — per-fan duty % |
| `CpuTempSensor.cs` | `IPluginSensor` — CPU temperature |
| `BrokerException.cs` | Error type for service/pipe failures |
| `lib/FanControl.Plugins.dll` | Vendored FanControl plugin SDK (compile-time reference only; © Rémi Mercier) |
