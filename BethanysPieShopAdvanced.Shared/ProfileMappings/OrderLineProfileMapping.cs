namespace BethanysPieShop.Shared.ProfileMappings;

public class OrderLineProfileMapping : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<OrderLine, OrderLineDto>()
            .Map(dest => dest.OrderDto, src => src.Order)
            .Map(dest => dest.PieDto, src => src.Pie);

        config.NewConfig<OrderLineDto, OrderLine>()
            .Map(dest => dest.Order, src => src.OrderDto)
            .Map(dest => dest.Pie, src => src.PieDto);
    }
}
