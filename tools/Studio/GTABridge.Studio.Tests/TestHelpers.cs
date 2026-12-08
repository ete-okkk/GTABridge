using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.Studio.Core;

namespace GTABridge.Studio.Tests
{
    internal sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "gtabridge-studio-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string Combine(params string[] parts)
        {
            string result = Path;
            foreach (string part in parts)
                result = System.IO.Path.Combine(result, part);
            return result;
        }

        public string WriteFile(string relativePath, string content, bool bom = false)
        {
            string full = Combine(relativePath);
            string directory = System.IO.Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(full, content, new UTF8Encoding(bom));
            return full;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch (Exception)
            {
            }
        }
    }

    internal sealed class FakeProcessRunner : IProcessRunner
    {
        public readonly List<ProcessRunRequest> Requests = new List<ProcessRunRequest>();
        public Func<ProcessRunRequest, ProcessRunResult> Handler;

        public Task<ProcessRunResult> RunAsync(
            ProcessRunRequest request,
            IProgress<string> output,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (output != null)
                output.Report("fake> " + request.ToDisplayString());

            ProcessRunResult result = Handler == null
                ? new ProcessRunResult(0, string.Empty, string.Empty, TimeSpan.Zero)
                : Handler(request);

            return Task.FromResult(result);
        }
    }

    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_handler(request));
        }

        public static StubHttpMessageHandler Json(string json)
        {
            return new StubHttpMessageHandler(request => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }

        public static StubHttpMessageHandler Failing()
        {
            return new StubHttpMessageHandler(request =>
                throw new HttpRequestException("sin red"));
        }
    }

    internal static class Fixtures
    {
        public const string CsprojWithFloatingVersion =
            "<Project Sdk=\"Microsoft.NET.Sdk\">\r\n" +
            "\r\n" +
            "  <PropertyGroup>\r\n" +
            "    <TargetFramework>net48</TargetFramework>\r\n" +
            "    <AssemblyName>MiPlugin.net</AssemblyName>\r\n" +
            "    <RootNamespace>MiPlugin</RootNamespace>\r\n" +
            "  </PropertyGroup>\r\n" +
            "\r\n" +
            "  <ItemGroup>\r\n" +
            "    <PackageReference Include=\"GTABridge.VC\" Version=\"1.*\" />\r\n" +
            "  </ItemGroup>\r\n" +
            "\r\n" +
            "</Project>\r\n";

        public const string NuGetIndex =
            "{ \"versions\": [ \"1.0.0\", \"1.0.1\", \"1.1.0-beta\" ] }";

        public static string PackageListJson(string version)
        {
            return "{" +
                "\"version\":1," +
                "\"parameters\":\"\"," +
                "\"projects\":[{" +
                "\"path\":\"C:\\\\x\\\\MiPlugin.csproj\"," +
                "\"frameworks\":[{" +
                "\"framework\":\"net48\"," +
                "\"topLevelPackages\":[{" +
                "\"id\":\"GTABridge.VC\"," +
                "\"requestedVersion\":\"" + version + "\"," +
                "\"resolvedVersion\":\"" + version + "\"" +
                "}]," +
                "\"transitivePackages\":[]" +
                "}]" +
                "}]" +
                "}";
        }

        public static void CreateGame(TempDirectory temp, string name = "game", long size = GameInstall.ExpectedExeSize)
        {
            string game = temp.Combine(name);
            Directory.CreateDirectory(game);
            using (FileStream stream = File.Create(Path.Combine(game, GameInstall.ExecutableName)))
                stream.SetLength(size);
        }

        public static string CreateProject(
            TempDirectory temp,
            string relativeDirectory,
            string name,
            string version = "1.0.1",
            string pluginsFolder = null)
        {
            string directory = temp.Combine(relativeDirectory);
            Directory.CreateDirectory(directory);

            string csproj = Path.Combine(directory, name + ".csproj");
            File.WriteAllText(csproj,
                CsprojWithFloatingVersion.Replace("Version=\"1.*\"", "Version=\"" + version + "\""),
                new UTF8Encoding(true));

            if (pluginsFolder != null)
            {
                LocalProps.Write(directory, pluginsFolder);
                Directory.CreateDirectory(pluginsFolder);
                File.WriteAllText(Path.Combine(pluginsFolder, name + ".net.dll"), "x");
            }

            return csproj;
        }

        /// <summary>Runner that simulates dotnet and creates the project on receiving `new gtabridge-plugin`.</summary>
        public static FakeProcessRunner CreateOrchestratorRunner(
            string csprojContent = null,
            string resolvedVersion = "1.0.1",
            Func<ProcessRunRequest, ProcessRunResult> overrides = null)
        {
            var runner = new FakeProcessRunner();
            string resolved = resolvedVersion;

            runner.Handler = request =>
            {
                if (overrides != null)
                {
                    ProcessRunResult custom = overrides(request);
                    if (custom != null)
                        return custom;
                }

                string first = request.Arguments.Count > 0 ? request.Arguments[0] : string.Empty;

                if (first == "--version")
                    return new ProcessRunResult(0, "8.0.100\n", string.Empty, TimeSpan.Zero);

                if (first == "new" && request.Arguments.Count > 1 && request.Arguments[1] == "gtabridge-plugin")
                {
                    string name = ValueAfter(request.Arguments, "-n");
                    string output = ValueAfter(request.Arguments, "-o");
                    Directory.CreateDirectory(output);
                    File.WriteAllText(
                        Path.Combine(output, name + ".csproj"),
                        csprojContent ?? CsprojWithFloatingVersion,
                        new UTF8Encoding(true));
                    return new ProcessRunResult(0, "The template was created successfully.", string.Empty, TimeSpan.Zero);
                }

                if (first == "list")
                    return new ProcessRunResult(0, PackageListJson(resolved), string.Empty, TimeSpan.Zero);

                return new ProcessRunResult(0, string.Empty, string.Empty, TimeSpan.Zero);
            };

            return runner;
        }

        public static string ValueAfter(List<string> arguments, string option)
        {
            int index = arguments.IndexOf(option);
            return index >= 0 && index + 1 < arguments.Count ? arguments[index + 1] : null;
        }
    }
}
