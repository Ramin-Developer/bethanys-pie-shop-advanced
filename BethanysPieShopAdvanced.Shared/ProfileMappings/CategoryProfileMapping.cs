namespace BethanysPieShop.Shared.ProfileMappings;

public class CategoryProfileMapping : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Category, CategoryDto>()
            .Map(dest => dest.PieList, src => src.Pies);

        config.NewConfig<CategoryDto, Category>()
            .Map(dest => dest.Pies, src => src.PieList);

        config.NewConfig<CategoryDto, DetailsCategoryDto>();
    }
}
