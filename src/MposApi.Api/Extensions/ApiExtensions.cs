using FluentValidation;
using MposApi.Contracts.Common;

namespace MposApi.Api.Extensions;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Application.Common.Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(ApiResponse<T>.Ok(result.Value!));
        }

        return Results.BadRequest(ApiResponse<T>.Fail(result.Error ?? "Request failed.", result.Errors));
    }

    public static IResult ToHttpResult(this Application.Common.Result result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(ApiResponse.Ok());
        }

        return Results.BadRequest(ApiResponse.Fail(result.Error ?? "Request failed.", result.Errors));
    }
}

public static class ValidationExtensions
{
    public static async Task<IResult?> ValidateRequestAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);

        if (validation.IsValid)
        {
            return null;
        }

        var errors = validation.Errors.Select(x => x.ErrorMessage).ToList();

        return Results.BadRequest(ApiResponse<T>.Fail("Validation failed.", errors));
    }
}
