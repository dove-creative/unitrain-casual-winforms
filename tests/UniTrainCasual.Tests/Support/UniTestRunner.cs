using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BlackThunder.UniTest;
using NUnit.Framework;

namespace BlackThunder.UniTrainCasual.Tests
{
    // Runs UniTest projects on one thread, writes the path history and checks the outcome.
    internal static class UniTestRunner
    {
        // Front
        public const int DefaultDepth = 100;

        // Internal
        // With UNITRAIN_WRITE_RUNS=1 the history is also saved under the target's docs/Runs folder.
        private const string WriteRunsVariable = "UNITRAIN_WRITE_RUNS";
        private const string RunStampVariable = "UNITRAIN_RUN_STAMP";


        // Content
        // Executes a project that offers one lab per step and expects every lab of the path to succeed.
        public static void RunPath<TModel>(Project<TModel> project, int length, string name, string docsDirectory)
            where TModel : Model, new() =>
            Run(project, () => project.Execute(length), length, $"path {name}", name, docsDirectory);

        public static void RunContinuous<TModel>(
            Project<TModel> project,
            int seed,
            int depth,
            string name,
            string docsDirectory)
            where TModel : Model, new() =>
            Run(project, () => project.ExecuteContinuously(depth, seed), depth,
                $"continuous {name} seed={seed}", $"{name}-seed{seed}", docsDirectory);

        private static void Run<TModel>(
            Project<TModel> project,
            Func<System.Threading.Tasks.Task<Node<TModel>>> execute,
            int depth,
            string title,
            string fileName,
            string docsDirectory)
            where TModel : Model, new()
        {
            var stopwatch = Stopwatch.StartNew();
            Node<TModel> root;
            try
            {
                root = SingleThreadContext.Run(execute);
            }
            finally
            {
                GameWorld.DisposeAll();
            }

            stopwatch.Stop();

            var report = root.GetReport();
            var reachedDepth = report.Nodes
                .Where(node => node.Status == "Success" || node.Status == "Failure")
                .Select(node => node.Depth)
                .DefaultIfEmpty()
                .Max();
            var succeeded = root.AllSucceed(out var cancelled);
            var outcome = "Passed";
            if (!succeeded) outcome = "Failed";
            else if (cancelled) outcome = "Cancelled";
            else if (reachedDepth != depth) outcome = "Incomplete";

            var log = new StringBuilder();
            var elapsed = stopwatch.Elapsed.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
            log.AppendLine($"UniTest {title} depth={reachedDepth}/{depth} labs={project.ProcessCount} "
                + $"elapsedMs={elapsed} outcome={outcome}");

            // Parent IDs keep the history of each candidate without repeating its prefix.
            log.AppendLine("node\tparent\tdepth\tstatus\tlab");
            foreach (var node in report.Nodes)
            {
                log.AppendLine($"{node.NodeId}\t{node.ParentId}\t{node.Depth}\t{node.Status}\t{node.LabId}");
                if (node.Error != null) log.AppendLine(node.Error.Details);
                if (node.ReportError != null) log.AppendLine(node.ReportError.Details);
            }

            TestContext.Out.Write(log.ToString());
            SaveRun(docsDirectory, fileName, log.ToString());

            var summary = log.ToString().Split('\n')[0].TrimEnd('\r');
            Assert.That(succeeded, Is.True, summary);
            Assert.That(cancelled, Is.False, summary);
            Assert.That(reachedDepth, Is.EqualTo(depth), summary);
        }

        private static void SaveRun(string docsDirectory, string fileName, string text)
        {
            if (Environment.GetEnvironmentVariable(WriteRunsVariable) != "1") return;

            var stamp = Environment.GetEnvironmentVariable(RunStampVariable);
            if (string.IsNullOrEmpty(stamp))
                stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

            var directory = Path.Combine(docsDirectory, "Runs");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, $"{stamp}-{fileName}.log"), text.Replace("\r\n", "\n"));
        }
    }
}
