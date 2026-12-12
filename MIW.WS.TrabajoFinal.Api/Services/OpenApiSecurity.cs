using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    public static class OpenApiSecurity
    {
        private const string Scheme = "Bearer";

        public static OpenApiOptions AddBearerSecurity(this OpenApiOptions options)
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes[Scheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token obtenido en POST /api/v1/auth/login"
                };
                return Task.CompletedTask;
            });

            return options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var authorize = metadata.OfType<AuthorizeAttribute>().ToList();
                if (authorize.Count == 0 || metadata.OfType<AllowAnonymousAttribute>().Any()) return Task.CompletedTask;

                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = Scheme } }] = []
                }];
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Falta el token o no es válido" });
                if (authorize.Any(a => a.Roles is not null))
                    operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Requiere rol Admin" });
                operation.Responses.TryAdd("503", new OpenApiResponse { Description = "Servicio de autenticación no disponible" });
                return Task.CompletedTask;
            });
        }
    }
}
