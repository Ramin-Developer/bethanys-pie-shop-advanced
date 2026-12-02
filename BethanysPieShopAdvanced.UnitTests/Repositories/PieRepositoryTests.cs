using BethanysPieShop.DataAccess.Context;
using BethanysPieShop.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BethanysPieShop.UnitTests.Repositories;

public class PieRepositoryTests
{
    [Theory]
    [InlineData(PieSortOption.IdAsc, 1, 2, 3)]
    [InlineData(PieSortOption.IdDesc, 3, 2, 1)]
    [InlineData(PieSortOption.CategoryIdAsc, 1, 2, 3)]
    [InlineData(PieSortOption.CategoryIdDesc, 3, 2, 1)]
    [InlineData(PieSortOption.CategoryNameAsc, 2, 1, 3)]
    [InlineData(PieSortOption.CategoryNameDesc, 3, 1, 2)]
    [InlineData(PieSortOption.NameAsc, 2, 3, 1)]
    [InlineData(PieSortOption.NameDesc, 1, 3, 2)]
    [InlineData(PieSortOption.PriceAsc, 2, 3, 1)]
    [InlineData(PieSortOption.PriceDesc, 1, 3, 2)]
    [InlineData((PieSortOption)999, 1, 2, 3)]
    public async Task GetSortedPies_OrdersBySelectedOption(
        PieSortOption sortOption, params int[] expectedIds)
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.GetSortedPies(sortOption).Select(pie => pie.Id).ToArray();

        result.Should().Equal(expectedIds);
    }

    [Fact]
    public async Task GetPies_OrdersByNameAndIncludesCategory()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.GetPies().ToArray();

        result.Select(pie => pie.Name).Should().Equal("Apple Pie", "Blueberry Pie", "Cherry Pie");
        result.Single(pie => pie.Id == 1).Category!.Name.Should().Be("Fruit Pies");
    }

    [Fact]
    public async Task GetPagedPies_UsesIdOrderAndRequestedPage()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.GetPagedPies(new RequestPage(2, 1)).Select(pie => pie.Id).ToArray();

        result.Should().Equal(2);
    }

    [Fact]
    public async Task GetSortedPaginatedPies_SortsBeforeApplyingPage()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.GetSortedPaginatedPies(
            new RequestPage(2, 1), PieSortOption.NameAsc).Select(pie => pie.Id).ToArray();

        result.Should().Equal(3);
    }

    [Fact]
    public async Task GetSortedPaginatedPies_WithNullPage_ThrowsArgumentNullException()
    {
        await using var context = CreateContext();
        var repository = new PieRepository(context);

        var act = () => repository.GetSortedPaginatedPies(null!, PieSortOption.IdAsc).ToArray();

        act.Should().Throw<ArgumentNullException>().WithParameterName("requestPage");
    }

    [Theory]
    [InlineData("Cherry", 1)]
    [InlineData("summer fruit", 1)]
    [InlineData("baked for summer", 2)]
    public async Task SearchPies_MatchesNameShortOrLongDescription(string query, int expectedId)
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.SearchPies(query, null).Select(pie => pie.Id).ToArray();

        result.Should().Equal(expectedId);
    }

    [Fact]
    public async Task SearchPies_WithEmptyQueryAndCategory_FiltersByCategory()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var result = repository.SearchPies(string.Empty, 2).Select(pie => pie.Id).ToArray();

        result.Should().Equal(2);
    }

    [Fact]
    public async Task UpdatePieAsync_UpdatesExistingPieAndReturnsAffectedRows()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var rowsAffected = await repository.UpdatePieAsync(new Pie
        {
            Id = 1,
            Name = "Updated Cherry Pie",
            CategoryId = 2,
            Price = 15m,
            ShortDescription = "updated description",
        });

        rowsAffected.Should().Be(1);
        var updatedPie = await context.Pies.AsNoTracking().SingleAsync(
            pie => pie.Id == 1, TestContext.Current.CancellationToken);
        updatedPie.Name.Should().Be("Updated Cherry Pie");
        updatedPie.CategoryId.Should().Be(2);
        updatedPie.Price.Should().Be(15m);
        updatedPie.ShortDescription.Should().Be("updated description");
    }

    [Fact]
    public async Task UpdatePieAsync_WhenPieDoesNotExist_ThrowsException()
    {
        await using var context = CreateContext();
        var repository = new PieRepository(context);

        var act = () => repository.UpdatePieAsync(new Pie { Id = 999, Name = "Missing" });

        await act.Should().ThrowAsync<Exception>().WithMessage("Pie not found.");
    }

    [Fact]
    public async Task UpdatePieAsync_WhenSaveThrowsConcurrencyException_ReturnsZeroAndDoesNotSave()
    {
        var databaseName = Guid.NewGuid().ToString();
        await using (var seedContext = CreateContext(databaseName))
        {
            seedContext.Pies.Add(new Pie { Id = 1, Name = "Original Pie", CategoryId = 1, Price = 5m });
            await seedContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var options = new DbContextOptionsBuilder<PieShopDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        await using (var context = new ConcurrencyFailingPieShopDbContext(options))
        {
            var repository = new PieRepository(context);
            var rowsAffected = await repository.UpdatePieAsync(
                new Pie { Id = 1, Name = "Concurrent Update", CategoryId = 1, Price = 6m });

            rowsAffected.Should().Be(0);
        }

        await using var verificationContext = CreateContext(databaseName);
        var storedPie = await verificationContext.Pies.AsNoTracking().SingleAsync(
            pie => pie.Id == 1, TestContext.Current.CancellationToken);
        storedPie.Name.Should().Be("Original Pie");
        storedPie.Price.Should().Be(5m);
    }

    [Fact]
    public async Task DeletePieAsync_WhenPieExists_DeletesItAndReturnsAffectedRows()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var rowsAffected = await repository.DeletePieAsync(2);

        rowsAffected.Should().Be(1);
        (await context.Pies.AnyAsync(pie => pie.Id == 2, TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task DeletePieAsync_WhenPieDoesNotExist_ReturnsZero()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new PieRepository(context);

        var rowsAffected = await repository.DeletePieAsync(999);

        rowsAffected.Should().Be(0);
        (await context.Pies.CountAsync(TestContext.Current.CancellationToken)).Should().Be(3);
    }

    private static PieShopDbContext CreateContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<PieShopDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;
        return new PieShopDbContext(options);
    }

    private static async Task<PieShopDbContext> CreateSeededContextAsync()
    {
        var context = CreateContext();
        context.Categories.AddRange(
            new Category { Id = 1, Name = "Fruit Pies" },
            new Category { Id = 2, Name = "Cheese Cakes" },
            new Category { Id = 3, Name = "Seasonal Pies" });
        context.Pies.AddRange(
            new Pie
            {
                Id = 1,
                Name = "Cherry Pie",
                CategoryId = 1,
                Price = 12m,
                ShortDescription = "summer fruit",
            },
            new Pie
            {
                Id = 2,
                Name = "Apple Pie",
                CategoryId = 2,
                Price = 5m,
                LongDescription = "baked for summer",
            },
            new Pie
            {
                Id = 3,
                Name = "Blueberry Pie",
                CategoryId = 3,
                Price = 8m,
                ShortDescription = "fresh berries",
            });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return context;
    }

    private sealed class ConcurrencyFailingPieShopDbContext(
        DbContextOptions<PieShopDbContext> options) : PieShopDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new DbUpdateConcurrencyException("Deterministic concurrency conflict for test.");
    }
}
