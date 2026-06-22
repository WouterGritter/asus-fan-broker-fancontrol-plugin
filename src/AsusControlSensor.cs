// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using System;
using FanControl.Plugins;

namespace FanControl.AsusFanBroker
{
    /// <summary>
    /// Writable control for one ASUS fan. FanControl calls <see cref="Set"/> with a
    /// fan-curve value in 0..100 while the control is enabled, and <see cref="Reset"/>
    /// once when it is disabled. Resetting sends 0%, which the service maps to disabling
    /// test mode for that fan so the ASUS driver resumes automatic control.
    /// </summary>
    internal sealed class AsusControlSensor : IPluginControlSensor
    {
        private readonly BrokerClient _client;
        private readonly int _index;
        private float? _applied;

        public AsusControlSensor(BrokerClient client, int index)
        {
            _client = client;
            _index = index;
        }

        public string Id => "AsusFanBroker/Control/" + _index;
        public string Name => "ASUS Fan " + (_index + 1);
        public float? Value { get; private set; }

        public void Set(float val)
        {
            int pct = (int)Math.Round(Math.Max(0f, Math.Min(100f, val)));
            try
            {
                _client.SetFanSpeed(_index, pct);
                _applied = pct;
            }
            catch
            {
                _applied = null;
            }
        }

        public void Reset()
        {
            try { _client.SetFanSpeed(_index, 0); } catch { /* best effort */ }
            _applied = null;
        }

        public void Update()
        {
            Value = _applied;
        }
    }
}
