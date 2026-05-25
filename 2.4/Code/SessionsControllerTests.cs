using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Controllers;
using TattooStudio.API.Data;
using TattooStudio.API.Models;
using Xunit;

namespace TattooStudio.Tests;

public class SessionsControllerTests
{
    private TattooContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<TattooContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new TattooContext(options);
    }

    [Fact]
    public async Task GetAll_ReturnsOkResult_WithListOfSessions()
    {
        using var context = GetInMemoryDbContext();
        var client = new Client { Id = 1, Name = "Олена", Phone = "+380991112233" };
        var master = new Master { Id = 1, Name = "Анна", Phone = "+380994445566" };
        var session = new Session { Id = 1, Title = "Сеанс 1", ScheduledAt = DateTime.UtcNow, Client = client, Master = master, Status = "Pending" };

        context.Clients.Add(client);
        context.Masters.Add(master);
        context.Sessions.Add(session);
        await context.SaveChangesAsync();

        var controller = new SessionsController(context);

        var result = await controller.GetAll();

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetById_ExistingId_ReturnsOkResult()
    {
        using var context = GetInMemoryDbContext();
        var client = new Client { Id = 2, Name = "Ігор", Phone = "+380501112233" };
        var master = new Master { Id = 2, Name = "Дмитро", Phone = "+380994445566" };
        var session = new Session { Id = 99, Title = "Спеціальний сеанс", ScheduledAt = DateTime.UtcNow, Client = client, Master = master, Status = "Confirmed" };

        context.Clients.Add(client);
        context.Masters.Add(master);
        context.Sessions.Add(session);
        await context.SaveChangesAsync();

        var controller = new SessionsController(context);

        var result = await controller.GetById(99);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetById_NotExistingId_ReturnsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var controller = new SessionsController(context); 

        var result = await controller.GetById(404);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Сеанс з ID=404 не знайдено.", notFoundResult.Value);
    }
}