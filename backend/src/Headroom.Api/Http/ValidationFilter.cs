// Runs the FluentValidation validator of every bound argument and turns failures into 422 (BLU-003 §1.1,
// CON-001 §3.1). Missing required fields are already rejected by model validation before this runs.
using System.Text.Json;
using FluentValidation;
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Headroom.Api.Http;

/// <summary>Global request validation.</summary>
internal sealed class ValidationFilter : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        foreach (var argument in context.ActionArguments.Values.OfType<object>())
        {
            if (services.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            if (!result.IsValid)
            {
                throw new DomainValidationException(result.Errors
                    .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray(), StringComparer.Ordinal));
            }
        }

        await next();
    }
}
