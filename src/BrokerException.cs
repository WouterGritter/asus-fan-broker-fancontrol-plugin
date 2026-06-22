// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using System;

namespace FanControl.AsusFanBroker
{
    /// <summary>Raised when the asus-fan-broker service reports an error or the pipe fails.</summary>
    public sealed class BrokerException : Exception
    {
        public BrokerException(string message) : base(message) { }
        public BrokerException(string message, Exception inner) : base(message, inner) { }
    }
}
