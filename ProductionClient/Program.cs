using System;
using System.Windows.Forms;
using System.Threading;

namespace ProductionClient
{
    internal static class Program
    {
        private static Mutex mutex = new Mutex(true, "MES_ProductionClient_SingleInstance_Mutex");

        [STAThread]
        static void Main()
        {
            // Forza l'uso del networking gestito per SqlClient ed evita qualsiasi dipendenza da DLL esterne/native (SNI)
            AppContext.SetSwitch("Switch.Microsoft.Data.SqlClient.UseManagedNetworkingOnWindows", true);

            if (!mutex.WaitOne(TimeSpan.Zero, true))
            {
                // Un'altra istanza è già in esecuzione, esci silenziosamente per evitare duplicati
                return;
            }

            try
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new LoginForm());
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
            }
        }
    }
}