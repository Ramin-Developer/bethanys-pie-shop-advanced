namespace BethanysPieShop.Admin.ProfileMappings;

public class PieMapping : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<PieAddViewModel, PieDto>()
            .Map(dest => dest.ShortDescription, src => src.PieDto!.ShortDescription)
            .Map(dest => dest.LongDescription, src => src.PieDto!.LongDescription)
            .Map(dest => dest.Price, src => src.PieDto!.Price)
            .Map(dest => dest.AllergyInformation, src => src.PieDto!.AllergyInformation)
            .Map(dest => dest.ImageThumbnailUrl, src => src.PieDto!.ImageThumbnailUrl)
            .Map(dest => dest.ImageUrl, src => src.PieDto!.ImageUrl)
            .Map(dest => dest.InStock, src => src.PieDto!.InStock)
            .Map(dest => dest.IsPieOfTheWeek, src => src.PieDto!.IsPieOfTheWeek)
            .Map(dest => dest.Name, src => src.PieDto!.Name)
            .Map(dest => dest.CategoryId, src => src.PieDto!.CategoryId);
    }
}
