using Microsoft.AspNetCore.Mvc;
using CommBank.Services;
using CommBank.Models;
using System.Text.Json;

namespace CommBank.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GoalController : ControllerBase
{
    private readonly IGoalsService _goalsService;
    private readonly IUsersService _usersService;

    public GoalController(IGoalsService goalsService, IUsersService usersService)
    {
        _goalsService = goalsService;
        _usersService = usersService;
    }

    [HttpGet]
    public async Task<List<Goal>> Get() =>
        await _goalsService.GetAsync();

    [HttpGet("{id:length(24)}")]
    public async Task<ActionResult<Goal>> Get(string id)
    {
        var goal = await _goalsService.GetAsync(id);

        if (goal is null)
        {
            return NotFound();
        }

        return goal;
    }

    [HttpGet("User/{id:length(24)}")]
    public async Task<List<Goal>?> GetForUser(string id) =>
        await _goalsService.GetForUserAsync(id);

    [HttpPost]
    public async Task<IActionResult> Post(Goal newGoal)
    {
        await _goalsService.CreateAsync(newGoal);

        if (newGoal.Id is not null && newGoal.UserId is not null)
        {
            var user = await _usersService.GetAsync(newGoal.UserId);

            if (user is not null && user.Id is not null)
            {
                if (user.GoalIds is not null)
                {
                    user.GoalIds.Add(newGoal.Id);
                }
                else
                {
                    user.GoalIds = new()
                    {
                        newGoal.Id
                    };
                }

                await _usersService.UpdateAsync(user.Id, user);
            }
        }

        return CreatedAtAction(nameof(Get), new { id = newGoal.Id }, newGoal);
    }

    [HttpPut("{id:length(24)}")]
public async Task<IActionResult> Update(string id, [FromBody] JsonElement updates)
{
    var goal = await _goalsService.GetAsync(id);

    if (goal is null)
    {
        return NotFound();
    }

    if (updates.ValueKind != JsonValueKind.Object)
    {
        return BadRequest();
    }

    var name = goal.Name;
    var icon = goal.Icon;
    var targetAmount = goal.TargetAmount;
    var targetDate = goal.TargetDate;

    foreach (var property in updates.EnumerateObject())
    {
        switch (property.Name.ToLowerInvariant())
        {
            case "name":
                if (property.Value.ValueKind != JsonValueKind.String &&
                    property.Value.ValueKind != JsonValueKind.Null)
                    return BadRequest("Invalid name");

                name = property.Value.GetString();
                break;

            case "icon":
                if (property.Value.ValueKind != JsonValueKind.String &&
                    property.Value.ValueKind != JsonValueKind.Null)
                    return BadRequest("Invalid icon");

                icon = property.Value.GetString();
                break;

            case "targetamount":
                if (property.Value.ValueKind != JsonValueKind.Number ||
                    !property.Value.TryGetUInt64(out targetAmount))
                    return BadRequest("Invalid target amount");
                break;

            case "targetdate":
                if (property.Value.ValueKind != JsonValueKind.String ||
                    !property.Value.TryGetDateTime(out targetDate))
                    return BadRequest("Invalid target date");
                break;
        }
    }

    goal.Name = name;
    goal.Icon = icon;
    goal.TargetAmount = targetAmount;
    goal.TargetDate = targetDate;

    await _goalsService.UpdateAsync(id, goal);

    return NoContent();
}

    [HttpDelete("{id:length(24)}")]
    public async Task<IActionResult> Delete(string id)
    {
        var goal = await _goalsService.GetAsync(id);

        if (goal is null)
        {
            return NotFound();
        }

        await _goalsService.RemoveAsync(id);

        return NoContent();
    }
}