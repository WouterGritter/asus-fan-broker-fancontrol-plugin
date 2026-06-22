// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using FanControl.Plugins;

namespace FanControl.AsusFanBroker
{
    /// <summary>CPU temperature (°C) reported by the ASUS WinIO driver via the service.</summary>
    internal sealed class CpuTempSensor : IPluginSensor
    {
        private readonly BrokerClient _client;

        public CpuTempSensor(BrokerClient client)
        {
            _client = client;
        }

        public string Id => "AsusFanBroker/CpuTemp";
        public string Name => "ASUS CPU Temperature";
        public float? Value { get; private set; }

        public void Update()
        {
            try { Value = _client.GetCpuTemp(); }
            catch { Value = null; }
        }
    }
}
