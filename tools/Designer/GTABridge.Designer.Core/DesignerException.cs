using System;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// A problem the designer can explain to the user: bad command line, project that does
    /// not build, form that cannot be opened. The message is shown as is, so it has to be
    /// written for a modder, not for a log.
    /// </summary>
    public sealed class DesignerException : Exception
    {
        /// <summary>Creates the exception with a user-facing message.</summary>
        public DesignerException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception with a user-facing message and its cause.</summary>
        public DesignerException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
