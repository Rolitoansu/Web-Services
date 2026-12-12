namespace MIW.WS.TrabajoFinal.Auth.Services
{
    public static class CorrelationId
    {
        public const string HeaderName = "X-Correlation-ID";

        public static string? Get(HttpContext? context) => context?.Items[HeaderName] as string;

        public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app) =>
            app.Use(async (context, next) =>
            {
                var received = context.Request.Headers[HeaderName].ToString();
                var id = received.Length is > 0 and <= 64 && received.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')
                    ? received
                    : Guid.NewGuid().ToString("N");
                context.Items[HeaderName] = id;
                context.Response.Headers[HeaderName] = id;
                await next();
            });
    }
}
