using System.Runtime.CompilerServices;

// The test project exercises the loader-facing plumbing (plugin labels, aliases of
// SetPluginEnabled, the lifecycle gate) without making it public API: none of it is
// something a mod should call directly.
[assembly: InternalsVisibleTo("GTASDKNET.Tests")]
