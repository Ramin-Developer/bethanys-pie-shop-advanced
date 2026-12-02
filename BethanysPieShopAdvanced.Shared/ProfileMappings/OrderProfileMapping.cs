namespace BethanysPieShop.Shared.ProfileMappings;

public class OrderProfileMapping : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Order, OrderDto>()
            .Map(dest => dest.OrderLineDtoList, src => src.OrderLines)
            .Map(dest => dest.AddressLine2, src => src.AddressLine1);

        config.NewConfig<OrderDto, Order>()
            .Map(dest => dest.OrderLines, src => src.OrderLineDtoList);
    }
}
