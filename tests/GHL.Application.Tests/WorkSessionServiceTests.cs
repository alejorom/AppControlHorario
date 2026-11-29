using GHL.Application.DTOs;
using GHL.Application.Services;
using GHL.Domain.Interfaces;
using GHL.Infrastructure.Data;
using GHL.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GHL.Application.Tests;

public class WorkSessionServiceTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly WorkSessionService _service;

    public WorkSessionServiceTests()
    {
        var dbName = $"GHLTestDb_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddDbContext<GHLDbContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddScoped<IWorkSessionRepository, WorkSessionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        _serviceProvider = services.BuildServiceProvider();
        _service = new WorkSessionService(_serviceProvider.GetRequiredService<IServiceScopeFactory>());
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenSessionBelongsToAnotherUser()
    {
        var created = await _service.ClockInAsync("user-a");

        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWorkSessionRepository>();

        var ownerResult = await repository.GetByIdAsync("user-a", created.Id);
        var otherUserResult = await repository.GetByIdAsync("user-b", created.Id);

        Assert.NotNull(ownerResult);
        Assert.Null(otherUserResult);
    }

    [Fact]
    public async Task StartBreakAsync_ThrowsInvalidOperationException_WhenOnlyAnotherUserHasActiveSession()
    {
        await _service.ClockInAsync("user-a");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.StartBreakAsync("user-b"));
    }

    [Fact]
    public async Task ClockOutAsync_ThrowsInvalidOperationException_WhenOnlyAnotherUserHasActiveSession()
    {
        await _service.ClockInAsync("user-a");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ClockOutAsync("user-b"));
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsOnlySessionsOfAuthenticatedUser()
    {
        await _service.ClockInAsync("user-a");
        await _service.ClockOutAsync("user-a");
        await _service.ClockInAsync("user-b");

        var historyB = await _service.GetHistoryAsync("user-b", new SessionHistoryRequestDto());

        Assert.Single(historyB.Sessions);
        Assert.All(historyB.Sessions, s => Assert.Equal("user-b", s.UserId));
    }

    [Fact]
    public async Task ClockInAsync_ThrowsInvalidOperationException_WhenUserAlreadyHasActiveSession()
    {
        await _service.ClockInAsync("user-a");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ClockInAsync("user-a"));
    }

    [Fact]
    public async Task StartBreakAsync_ThrowsInvalidOperationException_WhenUserAlreadyHasActiveBreak()
    {
        await _service.ClockInAsync("user-a");
        await _service.StartBreakAsync("user-a");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.StartBreakAsync("user-a"));
    }

    [Fact]
    public async Task ClockOutAsync_ThrowsInvalidOperationException_WhenBreakIsStillOpen()
    {
        await _service.ClockInAsync("user-a");
        await _service.StartBreakAsync("user-a");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ClockOutAsync("user-a"));
    }
}
