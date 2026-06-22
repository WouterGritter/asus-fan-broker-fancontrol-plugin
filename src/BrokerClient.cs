// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace FanControl.AsusFanBroker
{
    /// <summary>
    /// Talks to the asus-fan-broker service over its named pipe: one compact JSON
    /// request per line, one JSON response per line.
    ///
    /// The service's ownership model is keyed to the connection: <c>init</c> takes
    /// exclusive ownership, writes/<c>shutdown</c> are owner-only, and dropping the
    /// connection makes the service restore ASUS auto-control. So a single client
    /// instance holds one pipe open for the whole plugin lifetime; all sensors and
    /// controls share it. Every request is serialized under <see cref="_lock"/>
    /// because FanControl may update sensors and apply control values concurrently.
    /// </summary>
    internal sealed class BrokerClient : IDisposable
    {
        private const string PipeServer = ".";
        private const string PipeName = "asus-fan-broker"; // server side: \\.\pipe\asus-fan-broker
        private const int ConnectTimeoutMs = 3000;

        private readonly object _lock = new object();

        private NamedPipeClientStream _pipe;
        private StreamReader _reader;
        private StreamWriter _writer;

        public bool IsConnected
        {
            get { lock (_lock) { return _pipe != null && _pipe.IsConnected; } }
        }

        /// <summary>Connect and acquire the driver. Returns the fan count.</summary>
        public int Connect()
        {
            lock (_lock)
            {
                if (_pipe != null) throw new BrokerException("Already connected.");

                var pipe = new NamedPipeClientStream(PipeServer, PipeName, PipeDirection.InOut, PipeOptions.None);
                try
                {
                    pipe.Connect(ConnectTimeoutMs);
                }
                catch (Exception e)
                {
                    pipe.Dispose();
                    throw new BrokerException("Could not connect to the asus-fan-broker service. Is it installed and running?", e);
                }

                _pipe = pipe;
                // UTF-8 without BOM; '\n' line terminator to match the service.
                _reader = new StreamReader(_pipe, new UTF8Encoding(false));
                _writer = new StreamWriter(_pipe, new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };

                try
                {
                    return GetInt(RequestLocked("{\"op\":\"init\"}"), "fans");
                }
                catch
                {
                    CloseLocked();
                    throw;
                }
            }
        }

        /// <summary>Best-effort owner shutdown (restores ASUS auto-control), then close.</summary>
        public void Shutdown()
        {
            lock (_lock)
            {
                if (_pipe == null) return;
                try { RequestLocked("{\"op\":\"shutdown\"}"); }
                catch { /* closing the pipe alone also triggers service cleanup */ }
                finally { CloseLocked(); }
            }
        }

        public int GetFanCount()
        {
            return GetInt(Request("{\"op\":\"get_fan_count\"}"), "count");
        }

        public int GetFanSpeed(int index)
        {
            return GetInt(Request("{\"op\":\"get_fan_speed\",\"index\":" + index + "}"), "rpm");
        }

        public void SetFanSpeed(int index, int pct)
        {
            Request("{\"op\":\"set_fan_speed\",\"index\":" + index + ",\"pct\":" + pct + "}");
        }

        public int GetCpuTemp()
        {
            return GetInt(Request("{\"op\":\"get_cpu_temp\"}"), "celsius");
        }

        private Dictionary<string, object> Request(string json)
        {
            lock (_lock) { return RequestLocked(json); }
        }

        // Caller holds _lock.
        private Dictionary<string, object> RequestLocked(string json)
        {
            if (_pipe == null || !_pipe.IsConnected)
                throw new BrokerException("Not connected to the service.");

            try
            {
                _writer.Write(json);
                _writer.Write('\n');
                _writer.Flush();
            }
            catch (Exception e)
            {
                throw new BrokerException("Failed writing to the pipe.", e);
            }

            string line;
            try { line = _reader.ReadLine(); }
            catch (Exception e) { throw new BrokerException("Failed reading from the pipe.", e); }

            if (line == null) throw new BrokerException("Pipe closed by the server.");

            Dictionary<string, object> obj;
            try { obj = MiniJson.ParseObject(line); }
            catch (Exception e) { throw new BrokerException("Malformed JSON response: " + line, e); }

            if (obj.TryGetValue("error", out var err))
            {
                obj.TryGetValue("message", out var msg);
                throw new BrokerException(Convert.ToString(err) + ": " + Convert.ToString(msg));
            }
            if (obj.TryGetValue("ok", out var ok) && ok is bool b && !b)
                throw new BrokerException("Non-ok response.");

            return obj;
        }

        private static int GetInt(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out var v) || v == null)
                throw new BrokerException("Missing '" + key + "' in response.");
            return (int)Math.Round(Convert.ToDouble(v, CultureInfo.InvariantCulture));
        }

        // Caller holds _lock. Disposing the writer flushes and closes the underlying
        // pipe; the reader/pipe disposals are then no-ops but kept for clarity.
        private void CloseLocked()
        {
            try { _writer?.Dispose(); } catch { /* ignore */ }
            try { _reader?.Dispose(); } catch { /* ignore */ }
            try { _pipe?.Dispose(); } catch { /* ignore */ }
            _writer = null;
            _reader = null;
            _pipe = null;
        }

        public void Dispose()
        {
            lock (_lock) { CloseLocked(); }
        }
    }
}
