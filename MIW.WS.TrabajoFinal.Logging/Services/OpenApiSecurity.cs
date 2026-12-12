using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace MIW.WS.TrabajoFinal.Logging.Services
{
    public static class OpenApiSecurity
    {
        public static OpenApiOptions AddSecurity(this OpenApiOptions options)
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                    { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" };
                document.Components.SecuritySchemes["ApiKey"] = new OpenApiSecurityScheme
                    { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = ApiKeyService.HeaderName };
                return Task.CompletedTask;
            });

            return options.AddOperationTransformer((operation, context, _) =>
            {
                var scheme = context.Description.HttpMethod == "POST" ? "ApiKey" : "Bearer";
                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = scheme } }] = []
                }];
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Credenciales ausentes o no válidas" });
                return Task.CompletedTask;
            });
        }
    }
}
