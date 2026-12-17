namespace ProductionClient
{
    internal static class DbConfig
    {
        public static string AppVersion = "v2.1.0";

        // Copia questo file in DbConfig.cs (escluso da Git) e inserisci la tua stringa di connessione
        public static string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=mes_demo;Integrated Security=True;TrustServerCertificate=True;";
    }
}
