namespace MIW.WS.TrabajoFinal.Logging.Model
{
    public class Log
    {
        public long Id { get; set; }

        public string Service { get; set; } = string.Empty;

        public string Resource { get; set; } = string.Empty;

        public string Method { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;
        public string Level { get; set; } = LogLevel.Information.ToString();
        public DateTime Date { get; set; } = DateTime.Now;
    }
}
