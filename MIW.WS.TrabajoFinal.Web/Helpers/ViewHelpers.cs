using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;

namespace MIW.WS.TrabajoFinal.Web.Helpers
{
    public static class ViewHelpers
    {
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        /// <summary>Icono del sprite de Carburo (wwwroot/images/icons.svg).</summary>
        public static IHtmlContent Icon(string name, string css = "icon") => new HtmlString(
            $"<svg class=\"{css}\" focusable=\"false\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" aria-hidden=\"true\"><use href=\"/images/icons.svg#{name}\"></use></svg>");

        public static string Precio(decimal precio) => precio.ToString("0.000", Es) + " €";

        public static string Fecha(DateOnly fecha) => fecha.ToString("d 'de' MMMM 'de' yyyy", Es);

        public static string Venta(string codigo) => codigo == "R" ? "Venta restringida a socios" : "Venta al público";

        public static string Margen(string codigo) => codigo switch
        {
            "D" => "Margen derecho",
            "I" => "Margen izquierdo",
            _ => "No aplica"
        };

        public static string Remision(string codigo) => codigo.Equals("om", StringComparison.OrdinalIgnoreCase)
            ? "Otros medios (OM)"
            : "Directa al Ministerio (DM)";

        /// <summary>URL actual cambiando solo el número de página (conserva el resto de filtros).</summary>
        public static string ConPagina(HttpRequest request, int page)
        {
            var query = QueryHelpers.ParseQuery(request.QueryString.Value)
                .Where(q => !q.Key.Equals("page", StringComparison.OrdinalIgnoreCase))
                .SelectMany(q => q.Value.Select(v => new KeyValuePair<string, string>(q.Key, v ?? "")))
                .Append(new KeyValuePair<string, string>("page", page.ToString()));
            return request.Path + new QueryBuilder(query).ToQueryString();
        }
    }
}
