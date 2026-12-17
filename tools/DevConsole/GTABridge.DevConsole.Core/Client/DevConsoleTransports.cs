using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Client
{
    /// <summary>
    /// Abstracts how the viewer reaches a host session. <see cref="Connect"/> must return a
    /// stream positioned at the protocol hello (any transport handshake, such as the TLS
    /// authentication exchange, is consumed internally and never reaches the protocol parser
    /// or session recordings).
    /// </summary>
    public interface IDevConsoleTransport : IDisposable
    {
        string Description { get; }

        Stream Connect(int connectTimeoutMs, out bool fatal, out string error);
    }

    /// <summary>Local named-pipe transport (the protocol hello arrives immediately).</summary>
    public sealed class PipeDevConsoleTransport : IDevConsoleTransport
    {
        private readonly string _pipeName;

        public PipeDevConsoleTransport(string pipeName)
        {
            if (string.IsNullOrWhiteSpace(pipeName))
                throw new ArgumentException("pipe name is required", nameof(pipeName));
            _pipeName = DevConsoleClient.NormalizePipeName(pipeName);
        }

        public string Description => _pipeName;

        public Stream Connect(int connectTimeoutMs, out bool fatal, out string error)
        {
            fatal = false;
            error = null;
            var stream = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut,
                PipeOptions.Asynchronous);
            try
            {
                stream.Connect(connectTimeoutMs);
                return stream;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try { stream.Dispose(); } catch { }
                return null;
            }
        }

        public void Dispose()
        {
        }
    }

    /// <summary>Validated options for a remote TLS connection. The token is never logged.</summary>
    public sealed class TlsConnectionOptions
    {
        public string Host { get; }
        public int Port { get; }
        public string Token { get; }
        public string Fingerprint { get; }

        public string Endpoint => FormatEndpoint(Host, Port);

        public TlsConnectionOptions(string host, int port, string token, string fingerprint)
        {
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("host is required", nameof(host));
            if (port < 1 || port > 65535)
                throw new ArgumentOutOfRangeException(nameof(port));
            if (string.IsNullOrEmpty(token))
                throw new ArgumentException("token is required", nameof(token));
            string normalized;
            string error;
            if (!TryNormalizeFingerprint(fingerprint, out normalized, out error))
                throw new ArgumentException(error, nameof(fingerprint));
            Host = host.Trim();
            Port = port;
            Token = token;
            Fingerprint = normalized;
        }

        public static string FormatEndpoint(string host, int port)
        {
            string h = host ?? string.Empty;
            if (h.IndexOf(':') >= 0 && !h.StartsWith("[", StringComparison.Ordinal))
                h = "[" + h + "]";
            return h + ":" + port.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Parses host:port (bracketed IPv6 allowed); port 1..65535.</summary>
        public static bool TryParseEndpoint(string spec, out string host, out int port,
            out string error)
        {
            host = null;
            port = 0;
            error = null;
            string trimmed = (spec ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                error = "endpoint is required";
                return false;
            }
            string hostPart;
            string portPart;
            if (trimmed[0] == '[')
            {
                int close = trimmed.IndexOf(']');
                if (close < 0 || close + 2 > trimmed.Length || trimmed[close + 1] != ':')
                {
                    error = "expected [ipv6]:port";
                    return false;
                }
                hostPart = trimmed.Substring(1, close - 1);
                portPart = trimmed.Substring(close + 2);
            }
            else
            {
                int colon = trimmed.LastIndexOf(':');
                if (colon <= 0 || colon >= trimmed.Length - 1 || trimmed.IndexOf(':') != colon)
                {
                    error = "expected host:port";
                    return false;
                }
                hostPart = trimmed.Substring(0, colon);
                portPart = trimmed.Substring(colon + 1);
            }
            if (hostPart.Trim().Length == 0)
            {
                error = "host is required";
                return false;
            }
            int parsedPort;
            if (!int.TryParse(portPart, NumberStyles.None, CultureInfo.InvariantCulture, out parsedPort) ||
                parsedPort < 1 || parsedPort > 65535)
            {
                error = "port must be 1..65535";
                return false;
            }
            host = hostPart.Trim();
            port = parsedPort;
            return true;
        }

        /// <summary>Normalizes SHA-256 hex to 64 lowercase hex chars (accepts ':' '-' and spaces).</summary>
        public static bool TryNormalizeFingerprint(string value, out string normalized,
            out string error)
        {
            normalized = null;
            error = null;
            if (string.IsNullOrWhiteSpace(value))
            {
                error = "fingerprint is required (64 hex chars, SHA-256 of the host certificate)";
                return false;
            }
            var sb = new StringBuilder(64);
            foreach (char c in value)
            {
                if (c == ':' || c == '-' || char.IsWhiteSpace(c))
                    continue;
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                {
                    error = "fingerprint must contain only hex digits (and optional ':'/'-' separators)";
                    return false;
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            if (sb.Length != 64)
            {
                error = "fingerprint must be 64 hex characters (SHA-256)";
                return false;
            }
            normalized = sb.ToString();
            return true;
        }

        public static string ComputeFingerprint(X509Certificate certificate)
        {
            if (certificate == null)
                return null;
            byte[] raw = certificate.GetRawCertData();
            byte[] hash = SHA256.HashData(raw);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }

    /// <summary>
    /// TCP + TLS 1.2/1.3 transport with pinned server certificate (SHA-256) and shared-token
    /// authentication. The auth request/response lines are consumed here and never exposed to
    /// the protocol layer or recordings.
    /// </summary>
    public sealed class TlsTcpTransport : IDevConsoleTransport
    {
        private readonly TlsConnectionOptions _options;

        public TlsTcpTransport(TlsConnectionOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public string Description => _options.Endpoint;

        public Stream Connect(int connectTimeoutMs, out bool fatal, out string error)
        {
            fatal = false;
            error = null;
            int timeoutMs = connectTimeoutMs < 100 ? 100 : connectTimeoutMs;
            TcpClient client = new TcpClient();
            SslStream ssl = null;
            string pinError = null;
            try
            {
                using (var connectCts = new CancellationTokenSource(timeoutMs))
                {
                    client.ConnectAsync(_options.Host, _options.Port, connectCts.Token)
                        .AsTask().GetAwaiter().GetResult();
                }

                RemoteCertificateValidationCallback validation = (sender, certificate, chain, sslPolicyErrors) =>
                {
                    if (certificate == null)
                    {
                        pinError = "server presented no certificate";
                        return false;
                    }
                    string actual = TlsConnectionOptions.ComputeFingerprint(certificate);
                    if (!string.Equals(actual, _options.Fingerprint, StringComparison.Ordinal))
                    {
                        pinError = "certificate fingerprint mismatch (expected " +
                            ShortFingerprint(_options.Fingerprint) + ", got " +
                            ShortFingerprint(actual) + ")";
                        return false;
                    }
                    return true;
                };

                ssl = new SslStream(client.GetStream(), false, validation);
                using (var tlsCts = new CancellationTokenSource(timeoutMs))
                {
                    var authOptions = new SslClientAuthenticationOptions
                    {
                        TargetHost = _options.Host,
                        EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                        RemoteCertificateValidationCallback = validation
                    };
                    ssl.AuthenticateAsClientAsync(authOptions, tlsCts.Token)
                        .GetAwaiter().GetResult();
                }
                if (pinError != null)
                {
                    fatal = true;
                    error = pinError;
                    DisposeQuietly(ssl, client);
                    return null;
                }

                byte[] auth = Encoding.UTF8.GetBytes(DevConsoleProtocol.EncodeAuth(_options.Token) + "\n");
                ssl.Write(auth, 0, auth.Length);
                ssl.Flush();

                string line;
                string readError;
                if (!TryReadAuthResponse(ssl, timeoutMs, out line, out readError))
                {
                    error = readError ?? "authentication response failed";
                    DisposeQuietly(ssl, client);
                    return null;
                }

                string type;
                string serverError;
                int protocol;
                string parseError;
                if (!TryParseAuthResponse(line, out type, out protocol, out serverError, out parseError))
                {
                    fatal = true;
                    error = "invalid authentication response: " + (parseError ?? "parse error");
                    DisposeQuietly(ssl, client);
                    return null;
                }
                if (string.Equals(type, "authFail", StringComparison.Ordinal))
                {
                    fatal = true;
                    error = "authentication failed (check --token / GTABRIDGE_DEVCONSOLE_TOKEN)";
                    DisposeQuietly(ssl, client);
                    return null;
                }
                if (!string.Equals(type, "authOk", StringComparison.Ordinal))
                {
                    fatal = true;
                    error = "unexpected authentication response: " + type;
                    DisposeQuietly(ssl, client);
                    return null;
                }
                if (protocol != DevConsoleProtocol.Version)
                {
                    fatal = true;
                    error = "protocol mismatch during authentication: host speaks v" + protocol +
                        ", viewer expects v" + DevConsoleProtocol.Version;
                    DisposeQuietly(ssl, client);
                    return null;
                }

                Stream result = ssl;
                ssl = null;
                client = null;
                return result;
            }
            catch (OperationCanceledException)
            {
                error = "connection timed out";
                DisposeQuietly(ssl, client);
                return null;
            }
            catch (Exception ex)
            {
                if (pinError != null)
                {
                    fatal = true;
                    error = pinError;
                }
                else
                {
                    error = ex.Message;
                }
                DisposeQuietly(ssl, client);
                return null;
            }
        }

        private static void DisposeQuietly(IDisposable first, IDisposable second)
        {
            try { first?.Dispose(); } catch { }
            try { second?.Dispose(); } catch { }
        }

        private static string ShortFingerprint(string fingerprint)
        {
            if (string.IsNullOrEmpty(fingerprint))
                return "?";
            return fingerprint.Length <= 16 ? fingerprint : fingerprint.Substring(0, 16) + "...";
        }

        private static bool TryReadAuthResponse(Stream stream, int timeoutMs, out string line,
            out string error)
        {
            line = null;
            error = null;
            var bytes = new List<byte>(128);
            byte[] one = new byte[1];
            using (var cts = new CancellationTokenSource(timeoutMs))
            {
                try
                {
                    while (bytes.Count <= DevConsoleProtocol.MaxAuthLineLength)
                    {
                        int read = stream.ReadAsync(one.AsMemory(0, 1), cts.Token)
                            .AsTask().GetAwaiter().GetResult();
                        if (read <= 0)
                        {
                            error = "connection closed during authentication";
                            return false;
                        }
                        if (one[0] == (byte)'\n')
                        {
                            string text = Encoding.UTF8.GetString(bytes.ToArray());
                            if (text.Length > 0 && text[text.Length - 1] == '\r')
                                text = text.Substring(0, text.Length - 1);
                            line = text;
                            return true;
                        }
                        bytes.Add(one[0]);
                    }
                    error = "authentication response is too long";
                    return false;
                }
                catch (OperationCanceledException)
                {
                    error = "authentication response timed out";
                    return false;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }
        }

        private static bool TryParseAuthResponse(string line, out string type, out int protocol,
            out string serverError, out string error)
        {
            type = null;
            protocol = 0;
            serverError = null;
            error = null;
            if (string.IsNullOrWhiteSpace(line))
            {
                error = "empty response";
                return false;
            }
            try
            {
                using (JsonDocument document = JsonDocument.Parse(line))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        error = "response is not a JSON object";
                        return false;
                    }
                    if (root.TryGetProperty("type", out JsonElement typeElement) &&
                        typeElement.ValueKind == JsonValueKind.String)
                        type = typeElement.GetString();
                    if (string.IsNullOrEmpty(type))
                    {
                        error = "missing string 'type'";
                        return false;
                    }
                    if (root.TryGetProperty("protocol", out JsonElement protocolElement) &&
                        protocolElement.ValueKind == JsonValueKind.Number &&
                        protocolElement.TryGetInt32(out int parsed))
                        protocol = parsed;
                    if (root.TryGetProperty("error", out JsonElement errorElement) &&
                        errorElement.ValueKind == JsonValueKind.String)
                        serverError = errorElement.GetString();
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public void Dispose()
        {
        }
    }
}
