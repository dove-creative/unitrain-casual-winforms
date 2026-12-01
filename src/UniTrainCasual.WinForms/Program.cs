using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using BlackThunder.UniEngine.Core;
using BlackThunder.UniEngine.Infrastructure;

namespace BlackThunder.UniTrainCasual
{
    public static class Program
    {
        // Front
        // Set by the first error; the main loop stops so a failing frame is not repeated.
        public static bool IsFaulted { get; private set; }


        // Content
        [STAThread]
        private static int Main()
        {
            // The app is not DPI aware: Windows scales the window, so the engine buffer is usually
            // copied 1:1 with BitBlt instead of a CPU StretchBlt.
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => ExceptionHandler.Report(e.Exception);

            try
            {
                // UniEngine host setup: configuration, logging, exception policy and EventStream.Main.
                Bootstrapper.Initialize(
                    logger: (message, level) => Debug.WriteLine($"[{level}] {message}"),
                    exceptionHandler: Report,
                    applicationId: "UniTrainCasual");

                // A 1 ms timer resolution lets the main loop wait accurately for each 1/60 s frame.
                timeBeginPeriod(1);
                using var mainWindow = new MainWindow();
                Application.Idle += mainWindow.RunMainLoop;
                Application.Run(mainWindow);
                Application.Idle -= mainWindow.RunMainLoop;
            }
            catch (Exception exception)
            {
                Report(exception);
                return 1;
            }
            finally
            {
                timeEndPeriod(1);
                if (Bootstrapper.IsInitialized)
                {
                    EventStream.Main.Dispose();
                    Log.Print();
                }
            }

            return IsFaulted ? 1 : 0;
        }

        private static void Report(Exception exception)
        {
            string record;
            try
            {
                Log.Write(exception, LogLevel.Exception);
                Log.Print();
                record = "\n진단 기록: " + Log.DebugFilePath;
            }
            catch (Exception)
            {
                record = "\n" + exception.Message;
            }

            if (IsFaulted) return;
            IsFaulted = true;

            MessageBox.Show("실행 중 문제가 발생했습니다. 프로그램을 다시 실행해 주세요." + record,
                "UniTrain Casual", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
        }

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);
    }
}
