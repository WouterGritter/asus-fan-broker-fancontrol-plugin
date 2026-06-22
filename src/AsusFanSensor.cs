// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using FanControl.Plugins;

namespace FanControl.AsusFanBroker
{
    /// <summary>Read-only RPM sensor for one ASUS fan.</summary>
    internal sealed class AsusFanSensor : IPluginSensor
    {
        private readonly BrokerClient _client;
        private readonly int _index;

        public AsusFanSensor(BrokerClient client, int index)
        {
            _client = client;
            _index = index;
        }

        public string Id => "AsusFanBroker/Fan/" + _index;
        public string Name => "ASUS Fan " + (_index + 1);
        public float? Value { get; private set; }

        public void Update()
        {
            // A transient pipe failure shows up as a missing reading rather than
            // crashing the whole update cycle.
            try { Value = _client.GetFanSpeed(_index); }
            catch { Value = null; }
        }
    }
}
