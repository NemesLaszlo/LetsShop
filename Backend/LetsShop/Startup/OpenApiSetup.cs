using CommonLibraries.Core.ErrorHandling.DTOs;
using LetsShop.Common;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace LetsShop.Startup;

/// <summary>The description of the API, from which the frontend builds its client.</summary>
internal static class OpenApiSetup
{
    public static void Configure(OpenApiOptions options) => options.AddOperationTransformer(describeOperationAsync);

    private static async Task describeOperationAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancelToken)
    {
        // The name of the function in the client.
        if (context.Description.ActionDescriptor is ControllerActionDescriptor action)
            operation.OperationId = $"{action.ControllerName}_{action.ActionName}";

        await describeErrorsAsync(operation, context, cancelToken);
    }

    private static async Task describeErrorsAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancelToken)
    {
        var error = await context.GetOrCreateSchemaAsync(typeof(ErrorResponseDTO<ErrorCode>), null, cancelToken);
        context.Document!.AddComponent("ErrorResponseDTO", error);
        operation.Responses!["default"] = new OpenApiResponse
        {
            Description = "Any error",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new() { Schema = new OpenApiSchemaReference("ErrorResponseDTO", context.Document) }
            }
        };
    }
}
