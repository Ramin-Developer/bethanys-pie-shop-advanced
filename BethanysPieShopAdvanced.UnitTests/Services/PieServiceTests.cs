namespace BethanysPieShop.UnitTests.Services;

public class PieServiceTests
{
    private readonly IPieRepository _pieRepo = Substitute.For<IPieRepository>();
    private readonly ICategoryRepository _categoryRepo = Substitute.For<ICategoryRepository>();
    private readonly IMapper _mapper = Substitute.For<IMapper>();

    private PieService CreateSut() => new(_pieRepo, _categoryRepo, _mapper);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetPieByIdAsync_WithNonPositiveId_ThrowsEntityPropertyFormatException(int id)
    {
        var sut = CreateSut();

        Func<Task> act = () => sut.GetPieByIdAsync(id);

        await act.Should().ThrowAsync<EntityPropertyFormatException<Pie>>();
    }

    [Fact]
    public async Task GetPieByIdAsync_WhenPieNotFound_ThrowsEntityNotFoundException()
    {
        _pieRepo.GetPieByIdAsync(5).Returns((Pie?)null);
        var sut = CreateSut();

        Func<Task> act = () => sut.GetPieByIdAsync(5);

        await act.Should().ThrowAsync<EntityNotFoundException<Pie>>();
    }

    [Fact]
    public async Task GetPieByIdAsync_WhenPieExists_ReturnsMappedDto()
    {
        var pie = new Pie { Id = 5, Name = "Apple Pie" };
        _pieRepo.GetPieByIdAsync(5).Returns(pie);
        _mapper.Map<PieDto>(pie).Returns(new PieDto { Id = 5, Name = "Apple Pie" });
        var sut = CreateSut();

        var result = await sut.GetPieByIdAsync(5);

        result.Should().NotBeNull();
        result!.Id.Should().Be(5);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetPieByNameAsync_WithEmptyName_ThrowsEntityPropertyFormatException(string name)
    {
        var sut = CreateSut();

        Func<Task> act = () => sut.GetPieByNameAsync(name);

        await act.Should().ThrowAsync<EntityPropertyFormatException<Pie>>();
    }

    [Fact]
    public async Task GetPieByNameAsync_WhenNotFound_ReturnsNull()
    {
        _pieRepo.GetPieByNameAsync("Unknown").Returns((Pie?)null);
        var sut = CreateSut();

        var result = await sut.GetPieByNameAsync("Unknown");

        result.Should().BeNull();
    }

    [Fact]
    public async Task AddPieAsync_WithNull_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        Func<Task> act = () => sut.AddPieAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddPieAsync_WithEmptyName_ThrowsEntityPropertyFormatException(string name)
    {
        var sut = CreateSut();

        Func<Task> act = () => sut.AddPieAsync(new PieDto { Name = name });

        await act.Should().ThrowAsync<EntityPropertyFormatException<Pie>>();
    }

    [Fact]
    public async Task AddPieAsync_WithDuplicateName_ThrowsEntityDuplicationException()
    {
        _pieRepo.GetPieByNameAsync("Apple Pie").Returns(new Pie { Id = 1, Name = "Apple Pie" });
        var sut = CreateSut();

        Func<Task> act = () => sut.AddPieAsync(new PieDto { Name = "Apple Pie" });

        await act.Should().ThrowAsync<EntityDuplicationException<Pie>>();
    }

    [Fact]
    public async Task AddPieAsync_WithValidPie_ReturnsMappedDto()
    {
        var dto = new PieDto { Name = "Cherry Pie" };
        var entity = new Pie { Id = 10, Name = "Cherry Pie" };

        _pieRepo.GetPieByNameAsync("Cherry Pie").Returns((Pie?)null);
        _mapper.Map<Pie>(dto).Returns(entity);
        _pieRepo.AddPieAsync(entity).Returns(1);
        _mapper.Map<PieDto>(entity).Returns(new PieDto { Id = 10, Name = "Cherry Pie" });
        var sut = CreateSut();

        var result = await sut.AddPieAsync(dto);

        result.Should().NotBeNull();
        result.Id.Should().Be(10);
        await _pieRepo.Received(1).AddPieAsync(entity);
    }

    [Fact]
    public async Task GetPiesCountAsync_ReturnsRepositoryCount()
    {
        _pieRepo.GetPiesCountAsync().Returns(42);
        var sut = CreateSut();

        var count = await sut.GetPiesCountAsync();

        count.Should().Be(42);
    }

    [Fact]
    public async Task GetPiesAsync_UsesAsyncQueryableAndMapsSortedPies()
    {
        var pies = new TestAsyncEnumerable<Pie>(
        [
            new Pie { Id = 2, Name = "Cherry Pie" },
            new Pie { Id = 1, Name = "Apple Pie" },
        ]);
        _pieRepo.GetPies().Returns(pies);
        _mapper.Map<List<PieDto>>(Arg.Any<List<Pie>>()).Returns(
        [
            new PieDto { Id = 1, Name = "Apple Pie" },
            new PieDto { Id = 2, Name = "Cherry Pie" },
        ]);
        var sut = CreateSut();

        var result = await sut.GetPiesAsync();

        result.Select(pie => pie.Id).Should().Equal(1, 2);
    }

    [Fact]
    public async Task GetPagedPiesAsync_UsesRequestedPage()
    {
        var requestPage = new RequestPage(2, 5);
        var pies = new TestAsyncEnumerable<Pie>([new Pie { Id = 6, Name = "Peach Pie" }]);
        _pieRepo.GetPagedPies(requestPage).Returns(pies);
        _mapper.Map<List<PieDto>>(Arg.Any<List<Pie>>()).Returns([new PieDto { Id = 6, Name = "Peach Pie" }]);
        var sut = CreateSut();

        var result = await sut.GetPagedPiesAsync(requestPage);

        result.Should().ContainSingle(pie => pie.Id == 6);
    }

    [Fact]
    public async Task GetSortedPaginatedPiesAsync_PassesSortAndPageToRepository()
    {
        var requestPage = new RequestPage(1, 10);
        var pies = new TestAsyncEnumerable<Pie>([new Pie { Id = 3, Name = "Apple Pie" }]);
        _pieRepo.GetSortedPaginatedPies(requestPage, PieSortOption.NameAsc).Returns(pies);
        _mapper.Map<List<PieDto>>(Arg.Any<List<Pie>>()).Returns([new PieDto { Id = 3, Name = "Apple Pie" }]);
        var sut = CreateSut();

        var result = await sut.GetSortedPaginatedPiesAsync(requestPage, PieSortOption.NameAsc);

        result.Should().ContainSingle(pie => pie.Name == "Apple Pie");
    }

    [Fact]
    public async Task SearchPiesAsync_PassesCategoryAndQueryToRepository()
    {
        var pies = new TestAsyncEnumerable<Pie>([new Pie { Id = 4, Name = "Apple Crumble" }]);
        _pieRepo.SearchPies("Apple", 2).Returns(pies);
        _mapper.Map<List<PieDto>>(Arg.Any<List<Pie>>()).Returns([new PieDto { Id = 4, Name = "Apple Crumble" }]);
        var sut = CreateSut();

        var result = await sut.SearchPiesAsync(2, "Apple");

        result.Should().ContainSingle(pie => pie.Name == "Apple Crumble");
    }

    [Fact]
    public async Task UpdatePieAsync_WithValidDto_UpdatesExistingPie()
    {
        var dto = new PieDto { Id = 1, Name = "Apple Pie", CategoryId = 1, Price = 10m };
        var existingPie = new Pie { Id = 1, Name = "Old Name" };
        _pieRepo.GetPies().Returns(new TestAsyncEnumerable<Pie>([existingPie]));
        _pieRepo.GetPieByIdAsync(1).Returns(existingPie);
        _pieRepo.UpdatePieAsync(existingPie).Returns(1);
        var sut = CreateSut();

        var result = await sut.UpdatePieAsync(1, dto);

        result.Should().Be(1);
        await _pieRepo.Received(1).UpdatePieAsync(existingPie);
    }

    [Fact]
    public async Task UpdatePieAsync_WithMismatchedId_ThrowsEntityIdMismatchException()
    {
        var dto = new PieDto { Id = 2, Name = "Apple Pie", CategoryId = 1, Price = 10m };
        var sut = CreateSut();

        Func<Task> act = () => sut.UpdatePieAsync(1, dto);

        await act.Should().ThrowAsync<EntityIdMismatchException<Pie>>();
    }

    [Fact]
    public async Task DeletePieAsync_WhenPieExists_DeletesPie()
    {
        var pie = new Pie { Id = 7, Name = "Cherry Pie" };
        _pieRepo.GetPies().Returns(new TestAsyncEnumerable<Pie>([pie]));
        _pieRepo.DeletePieAsync(7).Returns(1);
        var sut = CreateSut();

        var result = await sut.DeletePieAsync(7);

        result.Should().Be(1);
        await _pieRepo.Received(1).DeletePieAsync(7);
    }

    [Fact]
    public async Task DeletePieAsync_WhenPieDoesNotExist_ThrowsEntityNotFoundException()
    {
        _pieRepo.GetPies().Returns(new TestAsyncEnumerable<Pie>([]));
        var sut = CreateSut();

        Func<Task> act = () => sut.DeletePieAsync(7);

        await act.Should().ThrowAsync<EntityNotFoundException<Pie>>();
    }
}
