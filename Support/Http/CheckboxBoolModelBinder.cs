using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Fixora.Support.Http;

public class CheckboxBoolModelBinder : IModelBinder
{
    private static readonly string[] TrueValues = { "1", "true", "on", "yes" };
    private static readonly string[] FalseValues = { "0", "false", "off", "no", "" };

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (result == ValueProviderResult.None)
        {
            if (bindingContext.ModelType == typeof(bool))
            {
                bindingContext.Result = ModelBindingResult.Success(false);
            }

            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);
        var raw = result.Values.LastOrDefault()?.Trim().ToLowerInvariant() ?? "";
        if (TrueValues.Contains(raw))
        {
            bindingContext.Result = ModelBindingResult.Success(true);
        }
        else if (FalseValues.Contains(raw))
        {
            bindingContext.Result = ModelBindingResult.Success(false);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "The value '" + raw + "' is not valid.");
        }

        return Task.CompletedTask;
    }
}

public class CheckboxBoolModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = context.Metadata.ModelType;

        return type == typeof(bool) || type == typeof(bool?) ? new CheckboxBoolModelBinder() : null;
    }
}
