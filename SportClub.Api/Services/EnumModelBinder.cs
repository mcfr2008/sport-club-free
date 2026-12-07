using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SportClub.Api.Services;

// ?fieldType=SEVEN_A_SIDE in a query string, the same name as in the JSON. MVC's own binder
// only knows SevenASide; dropping the underscores and ignoring case reads both.
public class EnumModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type.IsEnum ? new EnumModelBinder(type) : null;
    }
}

public class EnumModelBinder : IModelBinder
{
    private readonly Type _enumType;

    public EnumModelBinder(Type enumType)
    {
        _enumType = enumType;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrEmpty(value)) return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value, value);
        if (!int.TryParse(value, out _) && Enum.TryParse(_enumType, value.Replace("_", ""), ignoreCase: true, out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"'{value}' is not a valid value.");
        }
        return Task.CompletedTask;
    }
}
