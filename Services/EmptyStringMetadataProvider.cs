using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TruckFlow.Services;

/// <summary>
/// Не перетворює порожні поля форми на null. Завдяки цьому необов'язкові
/// поля можна залишати пустими, і вони зберігаються як порожній рядок.
/// </summary>
public sealed class EmptyStringMetadataProvider : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (context.Key.ModelType == typeof(string))
            context.DisplayMetadata.ConvertEmptyStringToNull = false;
    }
}
