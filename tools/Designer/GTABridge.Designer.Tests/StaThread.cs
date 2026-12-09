using System;
using System.Threading;

// The design surface and WinForms keep process-wide state (LicenseManager, TypeDescriptor
// caches); two design sessions on two STA threads must not overlap.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

namespace GTABridge.Designer.Tests
{
    /// <summary>Runs WinForms code on an STA thread, as the designer process does.</summary>
    internal static class StaThread
    {
        public static void Run(Action action)
        {
            Exception failure = null;
            Thread thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (failure != null)
                throw new Xunit.Sdk.XunitException(failure.ToString());
        }
    }
}
