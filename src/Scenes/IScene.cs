// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;

namespace TheLichKing.Scenes;

/// <summary>The player's input for one update.</summary>
/// <param name="SkipPressed">True on the update where the player first asks to skip.</param>
/// <param name="Pointer">The mouse position in the window.</param>
/// <param name="Clicked">True on the update where the left mouse button goes down.</param>
/// <param name="Held">True while the left mouse button is down.</param>
/// <param name="RightClicked">True on the update where the right mouse button goes down.</param>
/// <param name="QuitPressed">True on the update where the quit key goes down, if the scene closes something on it instead of the game closing.</param>
internal readonly record struct SceneInput(
    bool SkipPressed, Point Pointer, bool Clicked, bool Held = false, bool RightClicked = false,
    bool QuitPressed = false);

/// <summary>One screen of the game. The scene owns the graphics resources it creates.</summary>
internal interface IScene : IDisposable
{
    /// <summary>
    /// True if the player may resize the window on this scene. The others show in the fixed starting window.
    /// </summary>
    bool ResizableWindow => false;

    /// <summary>
    /// True while the scene has something the quit key closes first, such as an enlarged card; the key then
    /// reaches the scene as <see cref="SceneInput.QuitPressed"/> and does not close the game.
    /// </summary>
    bool ClosesOnQuit => false;

    /// <summary>
    /// Tells the scene whether the game is in full screen, where a window of another shape than the board is
    /// filled by the board at its own ratio, with black bars beside it, rather than by more of the board's colours.
    /// </summary>
    /// <param name="fullScreen">True while the game is in full screen.</param>
    void SetFullScreen(bool fullScreen) { }

    /// <summary>Advances the scene.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What the player did since the previous update.</param>
    /// <returns>This scene to stay on it, or the scene that replaces it.</returns>
    IScene Update(TimeSpan elapsed, SceneInput input);

    /// <summary>Draws the scene.</summary>
    void Draw();

    /// <summary>Pauses resources that keep running while scene updates are suspended.</summary>
    void Pause() { }
}
