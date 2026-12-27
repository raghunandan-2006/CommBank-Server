using CommBank.Models;
using CommBank.Services;

namespace CommBank.Tests.Fake;

public class FakeGoalsService : IGoalsService
{
    private readonly List<Goal> _goals;

    public Goal? LastUpdatedGoal { get; private set; }

    public FakeGoalsService(List<Goal> goals, Goal goal)
    {
        _goals = goals;
    }

    public Task<List<Goal>> GetAsync() =>
        Task.FromResult(_goals);

    public Task<List<Goal>?> GetForUserAsync(string id) =>
        Task.FromResult<List<Goal>?>(
            _goals.Where(g => g.UserId == id).ToList()
        );

    public Task<Goal?> GetAsync(string id) =>
        Task.FromResult(
            _goals.FirstOrDefault(g => g.Id == id)
        );

    public Task CreateAsync(Goal newGoal)
    {
        _goals.Add(newGoal);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(string id, Goal updatedGoal)
    {
        var index = _goals.FindIndex(g => g.Id == id);

        if (index >= 0)
        {
            _goals[index] = updatedGoal;
            LastUpdatedGoal = updatedGoal;
        }

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string id)
    {
        _goals.RemoveAll(g => g.Id == id);
        return Task.CompletedTask;
    }
}