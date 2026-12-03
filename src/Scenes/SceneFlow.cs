using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;

namespace TheLichKing.Scenes;

/// <summary>Makes the screens in the order AppData/Game/Flow.json lists them.</summary>
/// <param name="device">The graphics device.</param>
/// <param name="data">The loader for AppData files.</param>
/// <param name="flow">The order of the screens.</param>
internal sealed class SceneFlow(GraphicsDevice device, GameData data, FlowSettings flow)
{
    /// <summary>Makes the first screen.</summary>
    public IScene Start() => Create(0);

    /// <summary>Makes the title screen again, with the screens after it, as when a match is given up.</summary>
    public IScene ReturnToTitle() => Create(Math.Max(0, Array.IndexOf(flow.Scenes, SceneId.Title)));

    // Each screen is made only when the one before it finishes.
    private IScene Create(int index)
    {
        IScene Next() => Create(index + 1);
        return flow.Scenes[index] switch
        {
            SceneId.StudioIntro => new StudioIntroScene(device, data, Next),
            SceneId.DungineIntro => DungineIntroScene.Start(device, data, Next),
            SceneId.Title => new TitleScene(device, data, Next),
            SceneId.Board => new GameBoardScene(device, data),
            _ => throw new InvalidDataException($"Game/Flow.json names an unknown screen: {flow.Scenes[index]}."),
        };
    }
}
