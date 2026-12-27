using CommBank.Controllers;
using CommBank.Services;
using CommBank.Models;
using CommBank.Tests.Fake;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace CommBank.Tests;

public class GoalControllerTests
{
    private readonly FakeCollections collections;

    public GoalControllerTests()
    {
        collections = new();
    }

    [Fact]
    public async Task GetAll()
    {
        var goals = collections.GetGoals();
        var users = collections.GetUsers();

        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);

        GoalController controller = new(goalsService, usersService);

        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;

        var result = await controller.Get();

        var index = 0;

        foreach (Goal goal in result)
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(goals[index].Id, goal.Id);
            Assert.Equal(goals[index].Name, goal.Name);
            index++;
        }
    }

    [Fact]
    public async Task Get()
    {
        var goals = collections.GetGoals();
        var users = collections.GetUsers();

        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);

        GoalController controller = new(goalsService, usersService);

        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;

        var result = await controller.Get(goals[0].Id!);

        Assert.IsAssignableFrom<Goal>(result.Value);
        Assert.Equal(goals[0], result.Value);
        Assert.NotEqual(goals[1], result.Value);
    }

    [Fact]
    public async Task GetForUser()
    {
        // Arrange
        var goals = collections.GetGoals();
        var users = collections.GetUsers();

        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);

        GoalController controller = new(goalsService, usersService);

        // Act
        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;

        var result = await controller.GetForUser(goals[0].UserId!);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result!);

        foreach (Goal goal in result!)
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(goals[0].UserId, goal.UserId);
        }
    }
        private (GoalController Controller, FakeGoalsService Service, Goal Goal)
        CreateUpdateFixture()
    {
        var goals = collections.GetGoals();
        var users = collections.GetUsers();

        var service = new FakeGoalsService(goals, goals[0]);
        var controller = new GoalController(
            service,
            new FakeUsersService(users, users[0])
        );

        return (controller, service, goals[0]);
    }

    [Fact]
    public async Task GetForUser_FiltersOtherUsers()
    {
        var goals = new List<Goal>
        {
            new() { Id = "1", UserId = "user1" },
            new() { Id = "2", UserId = "user2" }
        };

        var users = collections.GetUsers();
        var service = new FakeGoalsService(goals, goals[0]);

        var controller = new GoalController(
            service,
            new FakeUsersService(users, users[0])
        );

        var result = await controller.GetForUser("user1");

        Assert.NotNull(result);
        var goal = Assert.Single(result!);
        Assert.Equal("user1", goal.UserId);
        Assert.Equal("1", goal.Id);
    }

    [Fact]
    public async Task UpdateIcon_PreservesExistingData()
    {
        var (controller, service, goal) = CreateUpdateFixture();

        var name = goal.Name;
        var amount = goal.TargetAmount;
        var balance = goal.Balance;
        var date = goal.TargetDate;
        var created = goal.Created;
        var userId = goal.UserId;

        using var body = JsonDocument.Parse("{\"icon\":\"🏠\"}");

        var result = await controller.Update(goal.Id!, body.RootElement);

        Assert.IsType<NoContentResult>(result);
        Assert.NotNull(service.LastUpdatedGoal);

        var saved = service.LastUpdatedGoal!;

        Assert.Equal("🏠", saved.Icon);
        Assert.Equal(name, saved.Name);
        Assert.Equal(amount, saved.TargetAmount);
        Assert.Equal(balance, saved.Balance);
        Assert.Equal(date, saved.TargetDate);
        Assert.Equal(created, saved.Created);
        Assert.Equal(userId, saved.UserId);
    }

    [Fact]
    public async Task UpdateGoal_PreservesIcon()
    {
        var (controller, service, goal) = CreateUpdateFixture();

        goal.Icon = "🏠";
        var originalBalance = goal.Balance;

        using var body = JsonDocument.Parse(
            "{\"name\":\"New Goal\",\"targetAmount\":25000," +
            "\"targetDate\":\"2028-01-01T00:00:00Z\"}"
        );

        var result = await controller.Update(goal.Id!, body.RootElement);

        Assert.IsType<NoContentResult>(result);
        Assert.NotNull(service.LastUpdatedGoal);

        var saved = service.LastUpdatedGoal!;

        Assert.Equal("New Goal", saved.Name);
        Assert.Equal(25000UL, saved.TargetAmount);
        Assert.Equal(new DateTime(2028, 1, 1), saved.TargetDate);
        Assert.Equal("🏠", saved.Icon);
        Assert.Equal(originalBalance, saved.Balance);
    }

    [Fact]
    public async Task UpdateIcon_CanRemoveIcon()
    {
        var (controller, service, goal) = CreateUpdateFixture();

        goal.Icon = "🚗";

        using var body = JsonDocument.Parse("{\"icon\":null}");

        var result = await controller.Update(goal.Id!, body.RootElement);

        Assert.IsType<NoContentResult>(result);
        Assert.NotNull(service.LastUpdatedGoal);
        Assert.Null(service.LastUpdatedGoal!.Icon);
    }

    [Fact]
    public async Task UpdateGoal_RejectsInvalidAmount()
    {
        var (controller, service, goal) = CreateUpdateFixture();

        var originalName = goal.Name;
        var originalAmount = goal.TargetAmount;

        using var body = JsonDocument.Parse(
            "{\"name\":\"Changed\",\"targetAmount\":-100}"
        );

        var result = await controller.Update(goal.Id!, body.RootElement);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(service.LastUpdatedGoal);
        Assert.Equal(originalName, goal.Name);
        Assert.Equal(originalAmount, goal.TargetAmount);
    }

    [Fact]
    public async Task UpdateGoal_ReturnsNotFound()
    {
        var (controller, service, goal) = CreateUpdateFixture();

        using var body = JsonDocument.Parse("{\"icon\":\"🚗\"}");

        var missingId = Guid.NewGuid().ToString("N")[..24];

        var result = await controller.Update(missingId, body.RootElement);

        Assert.IsType<NotFoundResult>(result);
        Assert.Null(service.LastUpdatedGoal);
    }
}