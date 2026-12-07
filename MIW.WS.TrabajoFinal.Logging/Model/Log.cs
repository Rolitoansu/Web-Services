namespace MIW.WS.TrabajoFinal.Logging.Model
{
    public class Log
    {
        public long Id { get; set; }

        /// <summary>Servicio que genera el log (esquema://host de la petición o nombre del servicio).</summary>
        public string Service { get; set; } = string.Empty;

        /// <summary>Recurso solicitado (ruta + query string) u operación.</summary>
        public string Resource { get; set; } = string.Empty;

        /// <summary>Método HTTP, operación SOAP o tarea que generó el log.</summary>
        public string Method { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;
        public string Level { get; set; } = LogLevel.Information.ToString();
        public DateTime Date { get; set; } = DateTime.Now;
    }
}
