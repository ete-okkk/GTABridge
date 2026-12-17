using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace GTABridge
{
    /// <summary>Host-enforced command policy for remote (TLS) viewers.</summary>
    internal enum DevConsoleRemotePolicy
    {
        Observe = 0,
        Control = 1,
        Full = 2
    }

    /// <summary>Validated remote listener configuration (token is kept only as SHA-256).</summary>
    internal sealed class DevConsoleRemoteConfig
    {
        public IPAddress Address;
        public int Port;
        public byte[] TokenHash;
        public DevConsoleRemotePolicy Policy = DevConsoleRemotePolicy.Observe;

        public bool IsEnabled
        {
            get
            {
                return Address != null && Port >= 0 && Port <= 65535 &&
                    TokenHash != null && TokenHash.Length == 32;
            }
        }
    }

    /// <summary>
    /// Remote attach helpers for the DevConsole host: environment parsing, token hashing and
    /// constant-time comparison, ephemeral certificate generation/fingerprint and the remote
    /// command policy. The network loop lives in <see cref="DevConsoleHost"/>; the wire
    /// primitives live in <see cref="DevConsoleProtocol"/>. No new NuGet dependencies.
    /// </summary>
    internal static class DevConsoleRemote
    {
        public const string ListenVariable = "GTABRIDGE_DEVCONSOLE_LISTEN";
        public const string TokenVariable = "GTABRIDGE_DEVCONSOLE_TOKEN";
        public const string TokenFileVariable = "GTABRIDGE_DEVCONSOLE_TOKEN_FILE";
        public const string PolicyVariable = "GTABRIDGE_DEVCONSOLE_REMOTE";

        public const int MinTokenLength = 16;
        public const int MaxTokenLength = DevConsoleProtocol.MaxAuthTokenLength;
        public const int MaxTokenFileBytes = 4 * 1024;
        public const int HandshakeTimeoutMs = 5000;
        public const int MaxAuthFailures = 5;
        public const int AuthFailureWindowMs = 60000;
        public const int AuthFailurePauseMs = 30000;

        public static string PolicyName(DevConsoleRemotePolicy policy)
        {
            switch (policy)
            {
                case DevConsoleRemotePolicy.Control: return "control";
                case DevConsoleRemotePolicy.Full: return "full";
                case DevConsoleRemotePolicy.Observe:
                default: return "observe";
            }
        }

        public static bool TryParsePolicy(string value, out DevConsoleRemotePolicy policy)
        {
            policy = DevConsoleRemotePolicy.Observe;
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0)
                return true;
            if (string.Equals(trimmed, "observe", StringComparison.OrdinalIgnoreCase))
            {
                policy = DevConsoleRemotePolicy.Observe;
                return true;
            }
            if (string.Equals(trimmed, "control", StringComparison.OrdinalIgnoreCase))
            {
                policy = DevConsoleRemotePolicy.Control;
                return true;
            }
            if (string.Equals(trimmed, "full", StringComparison.OrdinalIgnoreCase))
            {
                policy = DevConsoleRemotePolicy.Full;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Parses <c>address:port</c> (IPv4 or bracketed IPv6). Port 0 binds an ephemeral port
        /// and is exposed by the host after start (used by tests and advanced setups).
        /// </summary>
        public static bool TryParseListen(string spec, out IPAddress address, out int port,
            out string error)
        {
            address = null;
            port = 0;
            error = null;
            string trimmed = (spec ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                error = "empty address";
                return false;
            }

            string host;
            string portText;
            if (trimmed[0] == '[')
            {
                int close = trimmed.IndexOf(']');
                if (close < 0 || close + 2 > trimmed.Length || trimmed[close + 1] != ':')
                {
                    error = "expected [ipv6]:port";
                    return false;
                }
                host = trimmed.Substring(1, close - 1);
                portText = trimmed.Substring(close + 2);
            }
            else
            {
                int colon = trimmed.LastIndexOf(':');
                if (colon <= 0 || colon >= trimmed.Length - 1 || trimmed.IndexOf(':') != colon)
                {
                    error = "expected address:port";
                    return false;
                }
                host = trimmed.Substring(0, colon);
                portText = trimmed.Substring(colon + 1);
            }

            if (!IPAddress.TryParse(host, out address))
            {
                error = "invalid IP address";
                return false;
            }
            int parsedPort;
            if (!int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out parsedPort) ||
                parsedPort < 0 || parsedPort > 65535)
            {
                error = "invalid port";
                return false;
            }
            port = parsedPort;
            return true;
        }

        public static DevConsoleRemoteConfig FromEnvironment(Func<string, string> getEnvironment,
            out string warning)
        {
            warning = null;
            string listen = getEnvironment != null ? getEnvironment(ListenVariable) : null;
            if (string.IsNullOrWhiteSpace(listen))
                return null;

            string token = getEnvironment(TokenVariable);
            if (string.IsNullOrEmpty(token))
            {
                string tokenFile = getEnvironment(TokenFileVariable);
                if (!string.IsNullOrWhiteSpace(tokenFile))
                {
                    string fileToken;
                    string readWarning;
                    if (TryReadTokenFile(tokenFile, out fileToken, out readWarning))
                    {
                        token = fileToken;
                    }
                    else
                    {
                        warning = "remote listener disabled: " + readWarning;
                        return null;
                    }
                }
            }

            string policy = getEnvironment(PolicyVariable);
            return Build(listen, token, policy, out warning);
        }

        /// <summary>Builds a validated config from already-read values (used by tests).</summary>
        public static DevConsoleRemoteConfig Build(string listenSpec, string token,
            string policyValue, out string warning)
        {
            warning = null;
            IPAddress address;
            int port;
            string listenError;
            if (!TryParseListen(listenSpec, out address, out port, out listenError))
            {
                warning = "remote listener disabled: invalid " + ListenVariable + " value (" +
                    listenError + ")";
                return null;
            }

            string cleanedToken = (token ?? string.Empty).Trim();
            if (cleanedToken.Length == 0)
            {
                warning = "remote listener disabled: " + TokenVariable + " or " +
                    TokenFileVariable + " is required (never opens an unauthenticated listener)";
                return null;
            }
            if (cleanedToken.Length < MinTokenLength || cleanedToken.Length > MaxTokenLength)
            {
                warning = "remote listener disabled: token must be " + MinTokenLength + ".." +
                    MaxTokenLength + " characters";
                return null;
            }

            DevConsoleRemotePolicy policy;
            if (!TryParsePolicy(policyValue, out policy))
            {
                warning = "unknown " + PolicyVariable + " value '" +
                    DevConsoleProtocol.Truncate((policyValue ?? string.Empty).Trim(), 32) +
                    "'; using observe";
                policy = DevConsoleRemotePolicy.Observe;
            }

            return new DevConsoleRemoteConfig
            {
                Address = address,
                Port = port,
                TokenHash = HashToken(cleanedToken),
                Policy = policy
            };
        }

        private static bool TryReadTokenFile(string path, out string token, out string warning)
        {
            token = null;
            warning = null;
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    warning = "token file does not exist";
                    return false;
                }
                if (info.Length > MaxTokenFileBytes)
                {
                    warning = "token file is larger than " + MaxTokenFileBytes + " bytes";
                    return false;
                }
                string text = File.ReadAllText(path, Encoding.UTF8);
                int end = text.IndexOfAny(new[] { '\r', '\n' });
                string first = end >= 0 ? text.Substring(0, end) : text;
                token = first.Trim();
                if (token.Length == 0)
                {
                    warning = "token file is empty";
                    return false;
                }
                return true;
            }
            catch
            {
                warning = "token file could not be read";
                return false;
            }
        }

        public static byte[] HashToken(string token)
        {
            using (SHA256 sha = SHA256.Create())
                return sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? string.Empty));
        }

        /// <summary>Constant-time comparison of a candidate token against the configured hash.</summary>
        public static bool TokenMatches(byte[] expectedHash, string token)
        {
            if (expectedHash == null || expectedHash.Length != 32 || token == null ||
                token.Length < MinTokenLength || token.Length > MaxTokenLength)
                return false;
            byte[] actual = HashToken(token);
            int diff = 0;
            for (int i = 0; i < 32; i++)
                diff |= expectedHash[i] ^ actual[i];
            return diff == 0;
        }

        /// <summary>
        /// Policy decision for one remote command. Returns null when allowed, or the error
        /// message to report. The eval opt-in, confirmation, screener and timeouts are still
        /// enforced by the normal command path after this check.
        /// </summary>
        public static string CheckCommandPolicy(DevConsoleRemotePolicy policy, string name)
        {
            string policyName = PolicyName(policy);
            if (string.Equals(name, "eval", StringComparison.OrdinalIgnoreCase))
            {
                if (policy != DevConsoleRemotePolicy.Full)
                    return "remote policy '" + policyName + "' does not allow 'eval'";
                return null;
            }
            if (string.Equals(name, "snapshot", StringComparison.OrdinalIgnoreCase))
            {
                if (policy == DevConsoleRemotePolicy.Observe)
                    return "remote policy '" + policyName + "' does not allow host-write command 'snapshot'";
                return null;
            }

            DevConsoleCommandDefinition definition;
            if (DevConsoleCommandRegistry.TryResolve(name, out definition) &&
                definition != null && definition.Mutation &&
                policy == DevConsoleRemotePolicy.Observe)
            {
                return "remote policy '" + policyName + "' does not allow mutating command '" +
                    definition.FullName + "'";
            }
            return null;
        }

        /// <summary>
        /// Creates the ephemeral self-signed server certificate for one host start. The key is
        /// never persisted; the SHA-256 fingerprint is logged so viewers can pin it.
        /// </summary>
        public static bool TryCreateCertificate(string sessionId, out X509Certificate2 certificate,
            out string fingerprint, out string error)
        {
            certificate = null;
            fingerprint = null;
            error = null;
            try
            {
                using (RSA rsa = RSA.Create())
                {
                    rsa.KeySize = 2048;
                    int pid = System.Diagnostics.Process.GetCurrentProcess().Id;
                    string subject = "CN=GTABridge DevConsole " + pid.ToString(CultureInfo.InvariantCulture) +
                        " " + (sessionId ?? "devconsole");
                    var request = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256,
                        RSASignaturePadding.Pkcs1);
                    request.CertificateExtensions.Add(
                        new X509BasicConstraintsExtension(false, false, 0, false));
                    request.CertificateExtensions.Add(
                        new X509KeyUsageExtension(
                            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
                            false));
                    var eku = new OidCollection();
                    eku.Add(new Oid("1.3.6.1.5.5.7.3.1"));
                    request.CertificateExtensions.Add(
                        new X509EnhancedKeyUsageExtension(eku, false));

                    DateTimeOffset now = DateTimeOffset.UtcNow;
                    using (X509Certificate2 generated = request.CreateSelfSigned(now.AddHours(-1),
                        now.AddHours(12)))
                    {
                        if (generated == null || !generated.HasPrivateKey)
                        {
                            error = "ephemeral certificate has no private key";
                            return false;
                        }
                        // Re-import through PKCS#12 so SChannel/Windows owns a self-contained
                        // private key independent of the temporary RSA object.
                        byte[] pfx = generated.Export(X509ContentType.Pfx);
                        certificate = new X509Certificate2(pfx);
                    }
                    if (certificate == null || !certificate.HasPrivateKey)
                    {
                        error = "ephemeral certificate has no private key";
                        return false;
                    }
                    fingerprint = ComputeFingerprint(certificate);
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try { if (certificate != null) certificate.Dispose(); } catch { }
                certificate = null;
                return false;
            }
        }

        public static string ComputeFingerprint(X509Certificate2 certificate)
        {
            if (certificate == null)
                return null;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(certificate.RawData);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
