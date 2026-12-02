namespace BethanysPieShop.Shared.ProfileMappings;

public class PieProfileMapping : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Pie, PieDto>()
            .Map(dest => dest.CategoryName, src => CategoryHelper.GetCategoryName(src.CategoryId));

        config.NewConfig<PieDto, Pie>();
    }
}
