using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTABridge.Designer.Core;

namespace GTABridge.Designer.Tests
{
    /// <summary>Records the calls and answers with a scripted result.</summary>
    internal sealed class FakeProcessRunner : IProcessRunner
    {
        internal sealed class Call
        {
            public Call(string fileName, string arguments, string workingDirectory, TimeSpan timeout)
            {
                FileName = fileName;
                Arguments = arguments;
                WorkingDirectory = workingDirectory;
                Timeout = timeout;
            }

            public string FileName { get; }
            public string Arguments { get; }
            public string WorkingDirectory { get; }
            public TimeSpan Timeout { get; }
        }

        public List<Call> Calls { get; } = new List<Call>();

        public Func<Call, ProcessResult> Handler { get; set; }

        public Call BuildCall
        {
            get { return Calls.First(c => c.Arguments.StartsWith("build ", StringComparison.Ordinal)); }
        }

        public Call QueryCall
        {
            get { return Calls.First(c => c.Arguments.StartsWith("msbuild ", StringComparison.Ordinal)); }
        }

        public ProcessResult Run(string fileName, string arguments, string workingDirectory, TimeSpan timeout)
        {
            Call call = new Call(fileName, arguments, workingDirectory, timeout);
            Calls.Add(call);

            if (Handler == null)
                throw new InvalidOperationException("The test did not set a handler for the fake runner.");

            return Handler(call);
        }
    }

    /// <summary>A unique folder that is removed when the test ends (best effort).</summary>
    internal sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gtabridge-designer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string File(string relativePath, string content)
        {
            string full = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
            System.IO.File.WriteAllText(full, content);
            return full;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
