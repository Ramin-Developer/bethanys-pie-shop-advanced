namespace BethanysPieShop.IntegrationTests.Controllers;

public partial class AdminUiIntegrationTests(AdminWebApplicationFactory factory) : IClassFixture<AdminWebApplicationFactory>
{
    [Fact]
    public async Task PieIndex_RendersSeededPiesAsync()
    {
        _factory.ResetDb();

        using var response = await _client.GetAsync("/Pie/Index/", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Pies Overview");
        html.Should().Contain(PieValues.BirthdayPie);
    }

    [Fact]
    public async Task PieDetails_RendersSelectedPieAsync()
    {
        _factory.ResetDb();

        using var response = await _client.GetAsync("/Pie/Details/5", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain($"Details for the Pie: {PieValues.BirthdayPie}");
        html.Should().Contain(PieValues.BirthdayPieShortDesc);
    }

    [Fact]
    public async Task CategoryDetails_RendersCategoryAndItsPiesAsync()
    {
        _factory.ResetDb();

        using var response = await _client.GetAsync("/Category/Details/1", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain($"Details for the Category: {CategoryValues.FruitPies}");
        html.Should().Contain(PieValues.PecanPie);
    }

    [Fact]
    public async Task PieAdd_WithValidForm_CreatesPieAndRedirectsAsync()
    {
        _factory.ResetDb();
        var antiforgeryToken = await GetAntiforgeryTokenAsync("/Pie/Add/");
        const string pieName = "Admin Integration Test Pie";
        using var form = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", antiforgeryToken),
            new("PieDto.Name", pieName),
            new("PieDto.ShortDescription", "Created through the Admin UI."),
            new("PieDto.Price", "12.50"),
            new("PieDto.CategoryId", "1"),
            new("PieDto.InStock", "true")
        ]);

        using var response = await _client.PostAsync("/Pie/Add/", form, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.ToString().Should().Contain("Pie/Index");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PieShopDbContext>();
        var createdPie = await db.Pies.SingleOrDefaultAsync(
            pie => pie.Name == pieName, TestContext.Current.CancellationToken);
        createdPie.Should().NotBeNull();
        createdPie!.CategoryId.Should().Be(1);
        createdPie.Price.Should().Be(12.50m);
    }

    [Fact]
    public async Task PieAdd_WithMissingName_RendersValidationErrorWithoutCreatingAsync()
    {
        _factory.ResetDb();
        var antiforgeryToken = await GetAntiforgeryTokenAsync("/Pie/Add/");
        using var form = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", antiforgeryToken),
            new("PieDto.Name", string.Empty),
            new("PieDto.CategoryId", "1")
        ]);

        using var response = await _client.PostAsync("/Pie/Add/", form, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("The Name field is required.");
        html.Should().Contain("<option selected=\"selected\" value=\"1\">Fruit Pies</option>");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PieShopDbContext>();
        (await db.Pies.CountAsync(TestContext.Current.CancellationToken)).Should().Be(16);
    }

    [Fact]
    public async Task PieUpdate_RendersFormAndAntiforgeryTokenAsync()
    {
        _factory.ResetDb();

        using var response = await _client.GetAsync("/Pie/Update/5", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("name=\"PieDto.Name\"");
        html.Should().Contain("name=\"PieDto.CategoryId\"");
        _ = GetAntiforgeryToken(html);
    }

    [Fact]
    public async Task CategoryUpdate_WithValidForm_UpdatesCategoryAndRedirectsAsync()
    {
        _factory.ResetDb();
        var antiforgeryToken = await GetAntiforgeryTokenAsync("/Category/Update/1");
        var description = "Updated through the Admin MVC integration test.";
        using var form = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", antiforgeryToken),
            new("Id", "1"),
            new("Name", CategoryValues.FruitPies),
            new("Description", description),
            new("DateAdded", DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
        ]);

        using var response = await _client.PostAsync("/Category/Update/1", form, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.ToString().Should().Contain("Category/Index");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PieShopDbContext>();
        var updatedCategory = await db.Categories.FindAsync([1], TestContext.Current.CancellationToken);
        updatedCategory.Should().NotBeNull();
        updatedCategory!.Description.Should().Be(description);
    }

    [Fact]
    public async Task CategoryUpdate_WithMissingName_RendersValidationErrorWithoutUpdatingAsync()
    {
        _factory.ResetDb();
        var antiforgeryToken = await GetAntiforgeryTokenAsync("/Category/Update/1");
        using var form = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", antiforgeryToken),
            new("Id", "1"),
            new("Name", string.Empty),
            new("Description", "Should not be persisted."),
            new("DateAdded", DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
        ]);

        using var response = await _client.PostAsync("/Category/Update/1", form, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("The Name field is required.");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PieShopDbContext>();
        var category = await db.Categories.FindAsync([1], TestContext.Current.CancellationToken);
        category.Should().NotBeNull();
        category!.Name.Should().Be(CategoryValues.FruitPies);
        category.Description.Should().Be(CategoryValues.FruitPiesDecription);
    }

    private async Task<string> GetAntiforgeryTokenAsync(string path)
    {
        using var response = await _client.GetAsync(path, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return GetAntiforgeryToken(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private static string GetAntiforgeryToken(string html)
    {
        var input = AntiforgeryInputRegex().Match(html);
        input.Success.Should().BeTrue("the rendered form should include an anti-forgery token");

        var value = AntiforgeryValueRegex().Match(input.Value);
        value.Success.Should().BeTrue("the anti-forgery input should contain a token value");
        return value.Groups[1].Value;
    }

    [GeneratedRegex("<input[^>]*name=\"__RequestVerificationToken\"[^>]*>")]
    private static partial Regex AntiforgeryInputRegex();

    [GeneratedRegex("value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryValueRegex();

    private readonly AdminWebApplicationFactory _factory = factory;
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });
}
