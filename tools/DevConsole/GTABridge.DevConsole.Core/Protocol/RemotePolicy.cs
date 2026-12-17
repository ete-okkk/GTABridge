using System;

namespace GTABridge.DevConsole.Core.Protocol
{
    /// <summary>
    /// Viewer-side mirror of the host-enforced remote command policy. The host always enforces
    /// it; this helper only gives the viewer a clear local refusal and drives UI hints.
    /// </summary>
    public static class DevConsoleRemotePolicies
    {
        public const string Observe = "observe";
        public const string Control = "control";
        public const string Full = "full";

        /// <summary>Normalizes the hello.remotePolicy value; unknown values fall back to observe.</summary>
        public static string Normalize(string policy)
        {
            string value = (policy ?? string.Empty).Trim().ToLowerInvariant();
            if (value == Control || value == Full)
                return value;
            return Observe;
        }

        /// <summary>
        /// Returns the local refusal error for a command on a remote session, or null when the
        /// policy allows it (mutations still need confirmation and eval still needs the host's
        /// opt-in capability on top).
        /// </summary>
        public static string GetRefusal(bool remote, string policy, string commandName,
            bool isMutation)
        {
            if (!remote || string.IsNullOrEmpty(commandName))
                return null;
            string effective = Normalize(policy);
            if (string.Equals(commandName, "eval", StringComparison.OrdinalIgnoreCase))
                return effective == Full
                    ? null
                    : "remote policy '" + effective + "' does not allow 'eval'";
            if (string.Equals(commandName, "snapshot", StringComparison.OrdinalIgnoreCase))
                return effective == Observe
                    ? "remote policy '" + effective + "' does not allow host-write command 'snapshot'"
                    : null;
            if (effective == Observe && isMutation)
                return "remote policy '" + effective + "' does not allow mutating command '" +
                    commandName + "'";
            return null;
        }
    }
}
