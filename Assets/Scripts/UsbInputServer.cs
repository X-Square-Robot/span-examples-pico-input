using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Span.VrInput
{
    // Unity captures on the main thread. A separate writer cannot block XR rendering on a slow peer.
    internal sealed class UsbInputServer : IDisposable
    {
        public const int Port = 18765;
        readonly object gate = new object();
        readonly Queue<byte[]> outgoing = new Queue<byte[]>();
        readonly Queue<string> feedback = new Queue<string>();
        int session;
        readonly TcpListener listener;
        readonly Thread worker;
        TcpClient peer;
        bool closing;
        public bool Connected { get { lock (gate) return peer != null; } }
        public int Session { get { lock (gate) return session; } }

        public string NextFeedback(int expectedSession)
        {
            lock (gate)
                return session == expectedSession && feedback.Count > 0 ? feedback.Dequeue() : null;
        }

        public UsbInputServer()
        {
            listener = new TcpListener(IPAddress.Loopback, Port);
            listener.Start(1);
            worker = new Thread(Serve) { IsBackground = true, Name = "SPAN USB input" };
            worker.Start();
        }

        public void Publish(string pair)
        {
            lock (gate)
            {
                if (closing || peer == null) return;
                // Preserve button transitions during normal operation. Reset the connection rather than replay a backlog.
                if (outgoing.Count >= 2) { DropPeer(); return; }
                outgoing.Enqueue(Encoding.UTF8.GetBytes(pair));
                Monitor.PulseAll(gate);
            }
        }

        void Serve()
        {
            while (true)
            {
                TcpClient active = null;
                try
                {
                    active = listener.AcceptTcpClient();
                    active.NoDelay = true;
                    active.SendTimeout = 120;
                    active.SendBufferSize = 2048;
                    lock (gate)
                    {
                        if (closing) return;
                        peer = active;
                    }
                    var stream = active.GetStream();
                    var input = new byte[512];
                    var line = new StringBuilder();
                    bool oversized = false;
                    while (true)
                    {
                        byte[] pair;
                        lock (gate)
                        {
                            while (!closing && peer == active && outgoing.Count == 0) Monitor.Wait(gate);
                            if (closing || peer != active) break;
                            pair = outgoing.Dequeue();
                        }
                        stream.Write(pair, 0, pair.Length);
                        // Poll after publishing each XR sample. A partial command must never stall sampling.
                        if (stream.DataAvailable)
                        {
                            int size = stream.Read(input, 0, input.Length);
                            if (size == 0) break;
                            for (int i = 0; i < size; ++i)
                            {
                                if (input[i] == '\n')
                                {
                                    if (!oversized && line.Length > 0)
                                    {
                                        lock (gate)
                                            if (peer == active && feedback.Count < 8) feedback.Enqueue(line.ToString());
                                    }
                                    line.Clear();
                                    oversized = false;
                                }
                                else if (line.Length < 256) line.Append((char)input[i]);
                                else oversized = true;
                            }
                        }
                    }
                }
                catch (System.IO.IOException) { }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) when (IsClosing()) { }
                finally
                {
                    lock (gate) { if (peer == active) DropPeer(); }
                    active?.Close();
                }
                lock (gate) { if (closing) return; }
            }
        }

        bool IsClosing() { lock (gate) return closing; }

        // Called under gate. Never carry a pending input across focus, reference-space or peer changes.
        void DropPeer()
        {
            if (peer != null)
            {
                try { peer.Client?.Shutdown(SocketShutdown.Both); } catch (SocketException) { } catch (ObjectDisposedException) { }
                peer.Close();
                peer = null;
            }
            outgoing.Clear();
            feedback.Clear();
            ++session;
            Monitor.PulseAll(gate);
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (closing) return;
                closing = true;
                DropPeer();
            }
            listener.Stop();
        }
    }
}
