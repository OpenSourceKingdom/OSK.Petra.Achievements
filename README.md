# OSK.Petra.Achievements

Provides an engine-agnostic system for tracking achievements in a game. You describe your achievements and report what happens in
the game, and the library handles progress, prerequisites, milestones and saving. It can also keep a platform such as Steam or
Google Play up to date, and catches up later if the player was offline.

## Packages

| Package | What it contains |
|---|---|
| `OSK.Petra.Achievements` | The engine-agnostic achievement system |
| `OSK.Petra.Achievements.Storage.Local` | Saves progress to files on the player's device |
| `OSK.Petra.Godot.Achievements` | Resources and nodes to configure achievements in Godot |

There are no packages for Steam, Google Play or Apple Game Center yet. See [Platforms](#platforms) for how to connect one.

## Concepts

- `IAchievementSystem`: The entry point. It starts a session for a player.
- `IAchievementSession`: Tracks one player's achievements while they play something, such as a match, a level or a menu.
- `IAchievementDefinition`: An achievement as it's configured in the game, with the requirements to complete it.
- `IAchievementRequirement`: Something the player has to do. It decides which events count, and updates the progress.
- `IAchievementProgressEvent`: Something that happened in the game, such as defeating an enemy.
- `IAchievementDefinitionProvider`: Provides the achievements that are configured for the game.
- `IAchievementProgressRepository`: Saves the progress of players, such as to files on their device.
- `IAchievementPlatform`: Connects a platform such as Steam. It's optional.
- `IAchievementPlatformDescriptor`: Describes a platform, so that it's only created when the game is running on it.

## Getting started

In Godot, achievements and requirements are configured in the inspector, so you can skip to [Godot](#godot). Otherwise, start with
an event for something that happens in your game, and a requirement that counts it:

```csharp
public record EnemyDefeated(string EnemyType) : IAchievementProgressEvent;

public class DefeatEnemies(Guid id, string enemyType, int amount) : IAchievementRequirement
{
    public Guid Id => id;

    public IAchievementProgress GetInitialProgressState()
        => new IncrementalProgress { RequirementId = id, CurrentValue = 0, TargetValue = amount };

    public bool CanProcess(IAchievementProgressEvent progressEvent)
        => progressEvent is EnemyDefeated defeated && defeated.EnemyType == enemyType;

    public void ProcessEvent(AchievementProgressionContext context)
    {
        if (context.TryGetProgress(id, out var current) && current is IncrementalProgress progress)
        {
            context.SetProgress(id, progress with { CurrentValue = progress.CurrentValue + 1 });
        }
    }
}
```

Implement `IAchievementDefinition` with a class of your own, and provide your achievements:

```csharp
public class MyAchievementDefinitionProvider : IAchievementDefinitionProvider
{
    private readonly IAchievementDefinition[] _achievements =
    [
        new MyAchievement
        {
            // Saved progress is matched by id, so keep the ids the same once the game is released
            Id = Guid.Parse("5b0e6c0e-6f0c-4a55-9d0f-3f0f4c9c8a01"),
            Name = "Dragon Slayer",
            MilestoneInterval = AchievementMilestoneInterval.TwentyFivePercent,
            Requirements = [new DefeatEnemies(Guid.Parse("a4a1d1c7-38a6-4d0c-8b57-0d1f0c0b7e02"), "dragon", 100)]
        }
    ];

    public Task<PaginatedOutput<IAchievementDefinition>> GetDefinitionsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default)
        => Task.FromResult(Out.Page(_achievements.Skip((int)skip).Take((int)take), skip, take, _achievements.Length));
}
```

Register the services. Logging is required as well:

```csharp
services.AddLogging();
services.AddAchievementSystem();
services.AddLocalAchievementStorage(saveDirectory);
services.AddSingleton<IAchievementDefinitionProvider, MyAchievementDefinitionProvider>();
```

Then start a session, report what happens, and end it:

```csharp
var output = await achievementSystem.StartSessionAsync("player-1");
if (!output.IsSuccessful)
{
    // The player already has a session, or their progress couldn't be loaded
    return;
}

var session = output.Data;
session.OnAchievementEvent += achievementEvent =>
{
    switch (achievementEvent)
    {
        case AchievementMilestoneReachedEvent milestone:
            ShowMessage($"{milestone.Achievement.Name}: {milestone.Percentage}%");
            break;
        case AchievementCompletedEvent completed:
            ShowMessage($"{completed.Achievement.Name} completed!");
            break;
    }
};

await session.ProcessEventAsync(new EnemyDefeated("dragon"));

await session.EndAsync(AchievementSessionResult.Succeeded);
```

## Sessions

- A player can only have one session at a time. Players of a co-op game can each have their own, or share one. A shared session is
  only saved for the player it was started with.
- End a session with `Succeeded`, `Failed` or `Abandoned`. Disposing a session that wasn't ended abandons it.
- `ProcessEventAsync` returns an error if the progress couldn't be saved. The event wasn't counted, so it can be reported again.
- `GetAchievements` returns every achievement with the player's progress, to show in a UI. `ProgressionState.GetProgress()` gives
  the overall progress from 0 to 1. The list includes locked and secret achievements, and it's up to the UI to hide them.

By default, progress counts immediately and is always kept. Set a `SessionPolicy` on the achievement to change that:

| `CompletionBehavior` | When progress counts |
|---|---|
| `Immediate` | As soon as it's made |
| `OnSuccess` | When the session ends with `Succeeded` |
| `OnFailure` | When the session ends with `Failed` |
| `OnFinished` | When the session ends with `Succeeded` or `Failed` |

| `PersistenceMode` | What happens to progress if the achievement isn't completed |
|---|---|
| `Always` | It's saved, if it counts for how the session ended |
| `PerSession` | It's lost when the session ends, so the achievement has to be completed in one session |

## Prerequisites

An achievement with `PrerequisiteAchievementIds` is locked until all of those are completed, and its progress doesn't count until
then. To continue from an earlier achievement, start the next one at that amount. For example, "defeat 1000" after "defeat 600"
starts at 600, so the player needs 400 more.

## Milestones

Set a `MilestoneInterval` of 10%, 25% or 50% to raise an `AchievementMilestoneReachedEvent` when the player gets that far.

- Milestones are only raised for progress that's kept. If progress only counts at the end of a session, so do its milestones.
- If several are passed at once, only the highest is raised. If the achievement is completed, only the completed event is.
- Secret achievements don't raise milestones.

`AchievementProgressUpdatedEvent` is raised for every change, including progress that can still be lost.

## Saving progress

Without a repository, progress is only kept in memory and is lost when the game closes. A warning is logged when that's the case.
`AddLocalAchievementStorage` saves a file for each player:

- A file is only replaced once the new one is complete, and the previous version is kept as a backup. The backup is used if the
  file is damaged.
- `IncrementalProgress` works without any setup. Register any other type of progress that you create:

```csharp
services.AddLocalAchievementStorage(saveDirectory, options => options.AddProgressType<DistanceProgress>());
```

The name of the class is written to the file. If you rename the class after the game is released, pass its old name to
`AddProgressType` so that existing files can still be loaded.

To save progress somewhere else, register your own `IAchievementProgressRepository`.

## Platforms

For each platform that the game supports, implement `IAchievementPlatform` and add a descriptor for it. The constructor of the
platform can use any registered service:

```csharp
public class SteamPlatformDescriptor : AchievementPlatformDescriptor<SteamPlatform>
{
    public override AchievementPlatformName PlatformName => AchievementPlatformName.Steam;
}
```

Then register the platforms, and choose the one that the game is running on:

```csharp
services.AddAchievementSystem(options => options.Platform = AchievementPlatformName.Steam);
services.AddAchievementPlatform<SteamPlatformDescriptor>();
services.AddAchievementPlatform<GooglePlayPlatformDescriptor>();
```

- Only the chosen platform is created, so the others don't have to work on the device. SDKs that can't be compiled for a device
  still have to be left out of that build.
- If the chosen platform isn't registered or can't be created, an error is logged and progress isn't sent anywhere.
- Only achievements with an id for the platform in `ExternalIds` are tracked. Without a platform, all of them are.
- Progress is saved to the repository first, and sent to the platform in one update when the session ends. Completed achievements
  are sent right away, so that the player sees them when they earn them.
- If an update fails, an `AchievementSyncFailedEvent` is raised and it's tried again later, such as when the next session starts.
- If the platform can't be reached when a session starts, that session is only saved to the repository.
- An achievement that's completed on the platform is also completed in the repository.
- A warning is logged if an achievement can't be unlocked because the platform doesn't have its prerequisite.

If several players share a device, register an `IAchievementPlatformProvider` to choose the platform for each player. Otherwise,
they all update the account that's signed in.

## Message bus

If the game uses `OSK.Messages`, add `AddAchievementEventHandlers` to track every `IAchievementProgressEvent` that's sent:

```csharp
services.AddAchievementEventHandlers();
```

These events count for every active session. To update a single player, call `ProcessEventAsync` on their session instead.

## Godot

1. Create an `AchievementDefinitionResource` for each achievement, and add requirements to it. `IncrementalRequirementResource` counts
   events until a number is reached. Extend `AchievementRequirementResource<TProgressEvent, TProgress>` for anything else.
2. To only count certain targets, set a `StandardTargetMatcher` on the requirement, with the tags or resources that count.
3. List the achievements in an `AchievementInformationResource`, and set it on an `AchievementDefinitionProvider` node.
4. Register the node, where to save, and the platforms that the game supports:

```csharp
services.AddGodotAchievementSystem(definitionProvider);
services.AddLocalAchievementStorage(ProjectSettings.GlobalizePath("user://Achievements"));
services.AddAchievementPlatform<GooglePlayPlatformDescriptor>();
services.AddAchievementPlatform<GameCenterPlatformDescriptor>();
```

The platform is chosen when the game starts:

| Where the game is running | Platform |
|---|---|
| An export with the custom feature `steam` | Steam |
| Android | Google Play |
| iOS | Apple Game Center |
| Anywhere else | None, so progress is only saved to the repository |

To choose it yourself, such as for another store or to use Steam in the editor, set the option:

```csharp
services.AddGodotAchievementSystem(definitionProvider, options => options.Platform = AchievementPlatformName.Steam);
```

`IncrementalRequirementResource` counts events that implement `IIncrementalAchievementEvent`. Each event counts as one:

```csharp
public class EnemyDefeated(IAchievementTarget enemy) : IIncrementalAchievementEvent
{
    public IAchievementTarget Target => enemy;
}
```

The ids of achievements and requirements are created automatically. If you duplicate a resource, clear the ids on the copy so that
it gets new ones.

# Documentation
A [Docs Page](https://opensourcekingdom.github.io/OSK.Petra.Achievements/index.html) is available to help with code search

# Contributions and Issues
Any and all contributions are appreciated! Please be sure to follow the branch naming convention OSK-{issue number}-{deliminated}-{branch}-{name} as current workflows rely on it for automatic issue closure. Please submit issues for discussion and tracking using the github issue tracker.
