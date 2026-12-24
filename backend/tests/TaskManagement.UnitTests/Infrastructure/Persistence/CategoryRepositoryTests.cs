using FluentAssertions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Infrastructure.Persistence.Configurations;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Persistence;

public class CategoryRepositoryTests : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task GetAllAsync_SeededDatabase_ReturnsFourCategoriesSortedByName()
    {
        var result = await _host.Get<ICategoryRepository>().GetAllAsync(CancellationToken.None);

        result.Select(c => c.Name).Should().Equal("Other", "Personal", "Study", "Work");
        result.Select(c => c.Id).Should().BeEquivalentTo(CategoryConfiguration.SeededCategories.Values);
    }

    [Fact]
    public async Task ExistsAsync_SeededAndUnknownIds_ReturnsTrueOnlyForSeeded()
    {
        var sut = _host.Get<ICategoryRepository>();

        (await sut.ExistsAsync(CategoryConfiguration.SeededCategories["Work"], CancellationToken.None)).Should().BeTrue();
        (await sut.ExistsAsync(Guid.NewGuid(), CancellationToken.None)).Should().BeFalse();
    }
}
