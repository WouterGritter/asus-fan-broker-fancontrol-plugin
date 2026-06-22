// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using FanControl.Plugins;

namespace FanControl.AsusFanBroker
{
    /// <summary>
    /// FanControl plugin entry point. The lifecycle is Initialize => Load => Close,
    /// repeatable without side effects:
    ///   Initialize  connects to the asus-fan-broker service and acquires the driver (fan count).
    ///   Load        registers a fan + control per fan, plus a CPU temperature sensor.
    ///   Close       releases the driver (restoring ASUS auto-control) and disconnects.
    /// </summary>
    public sealed class AsusFanBrokerPlugin : IPlugin
    {
        private BrokerClient _client;
        private int _fanCount;

        public string Name => "ASUS Fan Broker";

        public void Initialize()
        {
            Close(); // be defensive: the lifecycle may be replayed on refresh
            _client = new BrokerClient();
            _fanCount = _client.Connect();
        }

        public void Load(IPluginSensorsContainer container)
        {
            if (_client == null || !_client.IsConnected) return;

            for (int i = 0; i < _fanCount; i++)
            {
                container.FanSensors.Add(new AsusFanSensor(_client, i));
                container.ControlSensors.Add(new AsusControlSensor(_client, i));
            }
            container.TempSensors.Add(new CpuTempSensor(_client));
        }

        public void Close()
        {
            if (_client != null)
            {
                _client.Shutdown();
                _client.Dispose();
                _client = null;
            }
            _fanCount = 0;
        }
    }
}
