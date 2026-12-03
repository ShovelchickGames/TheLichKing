// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;
using TheLichKing.Rules;

namespace TheLichKing.Data;

// The shapes of the JSON files in AppData.

/// <summary>AppData/Game/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="StartWindowWidth">The fixed window's width in pixels, for the intros and the title screen.</param>
/// <param name="StartWindowHeight">The fixed window's height in pixels.</param>
/// <param name="WindowWidth">The width in pixels the window takes when play begins.</param>
/// <param name="WindowHeight">The height in pixels the window takes when play begins.</param>
/// <param name="MinWindowWidth">The least width the window can be resized to.</param>
/// <param name="MinWindowHeight">The least height the window can be resized to.</param>
internal sealed record GameSettings(
    string WindowTitle, int StartWindowWidth, int StartWindowHeight,
    int WindowWidth, int WindowHeight, int MinWindowWidth, int MinWindowHeight)
{
    /// <summary>Checks that every window size is above zero, since the window's shape is worked out from them.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A size is zero or less.</exception>
    public GameSettings Validate(string file) =>
        StartWindowWidth > 0 && StartWindowHeight > 0 && WindowWidth > 0 && WindowHeight > 0
        && MinWindowWidth > 0 && MinWindowHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: every window width and height must be above 0.");
}

/// <summary>AppData/Game/Input.json</summary>
/// <param name="Skip">The keys and buttons that skip the intro, which a click also does.</param>
/// <param name="Quit">What closes the game.</param>
/// <param name="FullScreen">What switches between the window and full screen, once play has begun.</param>
/// <param name="Confirm">What answers yes to a question the game asks.</param>
/// <param name="Cancel">What answers no to a question the game asks.</param>
internal sealed record InputSettings(
    InputBinding Skip, InputBinding Quit, InputBinding FullScreen, InputBinding Confirm, InputBinding Cancel);

/// <summary>AppData/Game/Dialog.json: the questions the game asks, such as whether to leave the game.</summary>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="DesignWidth">The width of the area the sizes below are written for, which scales to the window.</param>
/// <param name="DesignHeight">The height of that area.</param>
/// <param name="DimColor">The colour the screen behind the question is darkened with.</param>
/// <param name="DimOpacityFraction">How strongly, 0 to 1.</param>
/// <param name="Panel">The box the question is in.</param>
/// <param name="Message">The question's words.</param>
/// <param name="Button">The two answer buttons.</param>
/// <param name="Dialogs">The questions, by the name Game/Flow.json gives a screen.</param>
internal sealed record DialogSettings(
    string Font, int DesignWidth, int DesignHeight, Color DimColor, float DimOpacityFraction,
    DialogPanel Panel, DialogMessage Message, DialogButton Button, Dictionary<string, DialogText> Dialogs)
{
    /// <summary>Checks that the design size is above zero.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The design size is zero or less.</exception>
    public DialogSettings Validate(string file) =>
        DesignWidth > 0 && DesignHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
}

/// <summary>The box a question is in, in design pixels.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Color">The fill.</param>
/// <param name="BorderColor">The outline's colour.</param>
/// <param name="BorderWidth">The outline's width.</param>
/// <param name="CornerRadius">The corner radius.</param>
internal sealed record DialogPanel(int Width, int Height, Color Color, Color BorderColor, int BorderWidth, int CornerRadius);

/// <summary>A question's words, in design pixels.</summary>
/// <param name="Size">The text size.</param>
/// <param name="Color">The colour.</param>
/// <param name="Top">The space between the box's top and the first line.</param>
/// <param name="MaxWidth">The width a line is wrapped to.</param>
/// <param name="MaxLines">The most lines.</param>
internal sealed record DialogMessage(int Size, Color Color, int Top, int MaxWidth, int MaxLines);

/// <summary>The yes and no buttons, in design pixels.</summary>
/// <param name="Width">The width of each.</param>
/// <param name="Height">The height of each.</param>
/// <param name="Gap">The space between them.</param>
/// <param name="BottomMargin">The space between them and the box's bottom.</param>
/// <param name="TextSize">The size of their words.</param>
/// <param name="CornerRadius">The corner radius.</param>
/// <param name="ConfirmColor">The yes button's fill.</param>
/// <param name="ConfirmHoverColor">Its fill under the pointer.</param>
/// <param name="ConfirmTextColor">Its words.</param>
/// <param name="CancelColor">The no button's fill.</param>
/// <param name="CancelHoverColor">Its fill under the pointer.</param>
/// <param name="CancelTextColor">Its words.</param>
internal sealed record DialogButton(
    int Width, int Height, int Gap, int BottomMargin, int TextSize, int CornerRadius,
    Color ConfirmColor, Color ConfirmHoverColor, Color ConfirmTextColor,
    Color CancelColor, Color CancelHoverColor, Color CancelTextColor);

/// <summary>What the game does when a question is answered yes.</summary>
internal enum DialogAction
{
    /// <summary>The game ends.</summary>
    ExitGame,
    /// <summary>The match is given up and the title screen comes back.</summary>
    ReturnToTitle
}

/// <summary>One question's words.</summary>
/// <param name="Message">The question.</param>
/// <param name="Confirm">The yes button's label.</param>
/// <param name="Cancel">The no button's label.</param>
/// <param name="OnConfirm">What the game does on yes.</param>
internal sealed record DialogText(string Message, string Confirm, string Cancel, DialogAction OnConfirm);

/// <summary>The keys and gamepad buttons for one action.</summary>
/// <param name="Keys">The keyboard keys.</param>
/// <param name="Buttons">The gamepad buttons.</param>
internal sealed record InputBinding(Keys[] Keys, Buttons[] Buttons)
{
    /// <summary>Checks whether the action is held.</summary>
    /// <param name="keyboard">The keyboard state.</param>
    /// <param name="gamePad">The gamepad state.</param>
    /// <returns><see langword="true"/> if any of its keys or buttons is down.</returns>
    public bool IsDown(KeyboardState keyboard, GamePadState gamePad) =>
        Array.Exists(Keys, keyboard.IsKeyDown) || Array.Exists(Buttons, gamePad.IsButtonDown);
}

/// <summary>AppData/Game/SGIntro/SGIntro.json</summary>
/// <param name="HoldSeconds">How long the last frame is held.</param>
/// <param name="FadeSeconds">How long the fade takes.</param>
/// <param name="FadeColor">The colour faded to.</param>
/// <param name="Ident">The animation itself.</param>
internal sealed record StudioIntroSettings(
    float HoldSeconds, float FadeSeconds, Color FadeColor, ShovelchickIntroSettings Ident);

/// <summary>AppData/Dungine/Dungine.json</summary>
/// <param name="Frames">A ZIP archive of JPEG frames, named in playback order.</param>
/// <param name="FramesPerSecond">The rate at which the frames were extracted.</param>
/// <param name="Sound">The WAV soundtrack.</param>
/// <param name="BarColor">The colour of the bars beside a picture that does not fill the window.</param>
internal sealed record DungineSettings(string Frames, double FramesPerSecond, string Sound, Color BarColor);

/// <summary>AppData/Game/TitleScreen/TitleScreen.json</summary>
/// <param name="BackgroundColor">The screen's colour.</param>
/// <param name="TopWordImage">The image of the upper word.</param>
/// <param name="MainWordImage">The image of the main word.</param>
/// <param name="MainWordWidthFraction">The main word's width as a part of the window's.</param>
/// <param name="MaxHeightFraction">The most of the window's height the title may take.</param>
/// <param name="WordGapFraction">The gap between the words as a part of the upper word's height.</param>
/// <param name="PlayButton">The Play button.</param>
/// <param name="AppearanceSound">Optional WAV file played when the title appears.</param>
internal sealed record TitleSettings(
    Color BackgroundColor,
    string TopWordImage,
    string MainWordImage,
    float MainWordWidthFraction,
    float MaxHeightFraction,
    float WordGapFraction,
    PlayButtonSettings PlayButton,
    string? AppearanceSound = null);

/// <summary>The Play button on the title screen.</summary>
/// <param name="Image">The button's image.</param>
/// <param name="DelaySeconds">How long the title shows before the button appears.</param>
/// <param name="HeightFraction">The button's height as a part of the window's.</param>
/// <param name="MaxSpaceFraction">The most of the space under the title the button may take.</param>
internal sealed record PlayButtonSettings(
    string Image, float DelaySeconds, float HeightFraction, float MaxSpaceFraction);

/// <summary>The screens of the game.</summary>
internal enum SceneId
{
    /// <summary>The studio intro.</summary>
    StudioIntro,
    /// <summary>The engine splash.</summary>
    DungineIntro,
    /// <summary>The title screen.</summary>
    Title,
    /// <summary>The card battles.</summary>
    Board
}

/// <summary>AppData/Game/Flow.json</summary>
/// <param name="Scenes">The screens in the order they show.</param>
/// <param name="Questions">
/// For a screen, the question in Game/Dialog.json that Esc asks there (or the window's Close button, if answering yes
/// ends the game); a screen with none ends the game at once. Optional.
/// </param>
internal sealed record FlowSettings(SceneId[] Scenes, Dictionary<SceneId, string>? Questions = null)
{
    /// <summary>Checks that the screens end on the board, which nothing leads on from.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The board is not the last screen, or appears twice, or a question is for a screen not listed.</exception>
    public FlowSettings Validate(string file)
    {
        if (Scenes.Length == 0 || Array.IndexOf(Scenes, SceneId.Board) != Scenes.Length - 1)
            throw new InvalidDataException($"{file}: \"scenes\" must end with Board, and list it only there.");

        foreach (SceneId scene in (IEnumerable<SceneId>?)Questions?.Keys ?? [])
        {
            if (!Scenes.Contains(scene))
                throw new InvalidDataException($"{file}: \"questions\" names {scene}, which is not in \"scenes\".");
        }

        return this;
    }
}

/// <summary>AppData/Match.json</summary>
/// <param name="Player">The player's side.</param>
/// <param name="Opponents">The computer's sides, in the order they are fought.</param>
/// <param name="Campaign">What follows each battle.</param>
internal sealed record MatchSettings(SideSettings Player, SideSettings[] Opponents, CampaignRules Campaign);

/// <summary>Who plays a side, and with which cards. The values are paths inside AppData.</summary>
/// <param name="Character">The character or mob data file.</param>
/// <param name="Portrait">The portrait image.</param>
/// <param name="Deck">The deck file. Left out when the character or mob file holds the deck.</param>
internal sealed record SideSettings(string Character, string Portrait, string? Deck = null);

/// <summary>A data file in an Actor or Mob folder, for the characters the game reads.</summary>
/// <param name="Name">The name shown on the board.</param>
/// <param name="Description">A short description.</param>
/// <param name="Title">An epithet, if there is one.</param>
/// <param name="Biography">The longer story, if there is one.</param>
/// <param name="Behavior">How it plays as the computer opponent. Required for the opponent.</param>
/// <param name="Deck">Its deck, unless Match.json names a deck file for it. An actor not in a match keeps one too.</param>
/// <param name="Cards">The cards this mob owns. They join the library with the cards of the sets.</param>
/// <param name="Colors">The colours of the character or mob itself, each naming a frame in Card/Frames.json. They are separate from the colours of its cards.</param>
internal sealed record CharacterData(
    string Name,
    string Description,
    string? Title = null,
    string? Biography = null,
    OpponentBehavior? Behavior = null,
    DeckEntry[]? Deck = null,
    CardDefinition[]? Cards = null,
    string[]? Colors = null)
{
    /// <summary>Checks that the colours, if there are any, each name a card frame.</summary>
    /// <param name="file">The file naming the character, used in the error message.</param>
    /// <param name="frames">The colour names that have a frame.</param>
    /// <returns>This character.</returns>
    /// <exception cref="InvalidDataException">The list is empty, repeats a colour, or names one with no frame.</exception>
    public CharacterData Validate(string file, IEnumerable<string> frames)
    {
        if (Colors is null)
            return this;

        if (Colors.Length == 0)
            throw new InvalidDataException($"{file} has an empty \"colors\" list; leave it out or name a color.");
        string[] known = [.. frames];
        foreach (string color in Colors)
        {
            if (!known.Contains(color))
                throw new InvalidDataException($"{file} has the color \"{color}\", which has no frame in Card/Frames.json.");
        }

        if (Colors.Distinct().Count() != Colors.Length)
            throw new InvalidDataException($"{file} lists a color more than once in \"colors\".");
        return this;
    }
}

/// <summary>AppData/Game/Fonts/UiFont.json and CardFont.json: which font to draw text with.</summary>
/// <param name="File">The TrueType font file, with its path inside AppData. Its licence sits beside it.</param>
/// <param name="BaselineFraction">How far down a line the letters' baseline is, as a part of the text size; the font's own if left out.</param>
/// <param name="LineHeightFraction">The height of a line as a part of the text size; the font's own if left out.</param>
internal sealed record FontFile(string File, float? BaselineFraction = null, float? LineHeightFraction = null);

/// <summary>AppData/GameBoard/GameBoard.json. Positions are in pixels of the design size.</summary>
/// <param name="Font">The font file.</param>
/// <param name="CardFont">The font file for words on cards.</param>
/// <param name="ManaFont">The font file for the Mana numbers, a regular weight.</param>
/// <param name="CardFrames">The file naming the coloured card frames and where words go on them.</param>
/// <param name="DesignWidth">The width the layout is made for.</param>
/// <param name="DesignHeight">The height the layout is made for.</param>
/// <param name="Colors">The board's colours.</param>
/// <param name="Layout">Where things go.</param>
/// <param name="Timing">How fast the computer plays.</param>
/// <param name="Text">The words shown.</param>
/// <param name="Style">Text sizes, borders and spacing.</param>
internal sealed record BoardSettings(
    string Font,
    string CardFont,
    string ManaFont,
    string CardFrames,
    int DesignWidth,
    int DesignHeight,
    BoardColors Colors,
    BoardLayout Layout,
    BoardTiming Timing,
    BoardText Text,
    BoardStyle Style)
{
    /// <summary>Checks the values the board divides by, and the sort order.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A design size, sleep timing or sort order is out of range.</exception>
    public BoardSettings Validate(string file)
    {
        SleepStyle sleep = Style.Sleep;
        if (DesignWidth <= 0 || DesignHeight <= 0)
            throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
        if (sleep.CycleSeconds <= 0 || sleep.FadeInSeconds <= 0 || sleep.FadeOutSeconds <= 0 || sleep.PopFraction <= 0)
        {
            throw new InvalidDataException(
                $"{file}: style.sleep needs a cycleSeconds, fadeInSeconds, fadeOutSeconds and popFraction above 0.");
        }

        if (Layout.HandFullCount <= 0)
            throw new InvalidDataException($"{file}: layout.handFullCount must be above 0.");

        Layout.HandSortButton.Validate(file);
        string? unlabelled = Layout.HandSortButton.Order.FirstOrDefault(key => !Text.SortLabels.ContainsKey(key));
        if (unlabelled is not null)
            throw new InvalidDataException($"{file}: text.sortLabels has no label for the sort key \"{unlabelled}\".");
        if (Style.PileBadges.ReservedDigits < 1)
            throw new InvalidDataException($"{file}: style.pileBadges.reservedDigits must be at least 1.");

        return this;
    }
}

/// <summary>How a dragged card floats.</summary>
/// <param name="LiftSeconds">How long it takes to rise into the air.</param>
/// <param name="Scale">Its size in the air as a part of its size in hand.</param>
/// <param name="BobPixels">How far it bobs up and down.</param>
/// <param name="PeriodSeconds">How long one bob takes.</param>
/// <param name="TiltDegrees">How far it rocks to either side.</param>
/// <param name="ShadowOffsetY">How far below it the shadow falls.</param>
/// <param name="ShadowSpread">How soft the shadow's edge is.</param>
/// <param name="ShadowOpacityFraction">How dark the shadow is.</param>
internal sealed record FloatStyle(
    float LiftSeconds, float Scale, float BobPixels, float PeriodSeconds, float TiltDegrees,
    int ShadowOffsetY, int ShadowSpread, float ShadowOpacityFraction);

/// <summary>Text sizes, borders and spacing on the board, in design pixels.</summary>
/// <param name="Panel">The name, life and pile lines beside each portrait.</param>
/// <param name="Borders">Border thicknesses.</param>
/// <param name="SlotOutline">The dashed outline of an empty slot.</param>
/// <param name="PortraitRing">The rings round the portraits.</param>
/// <param name="LifeBadge">The circle at the bottom of a portrait that shows its life.</param>
/// <param name="ManaBadge">The curved band at the top of a portrait that shows its Mana.</param>
/// <param name="PileBadges">The smaller circles beside it for the deck, discards and destroyed cards.</param>
/// <param name="Corners">How rounded cards and slots are.</param>
/// <param name="Card">The face of a card.</param>
/// <param name="Button">The words on a button.</param>
/// <param name="Result">The end of game overlay.</param>
/// <param name="Glow">The size and strength of a glow.</param>
/// <param name="Sleep">The animation over a sleeping creature.</param>
/// <param name="Float">How a dragged card floats.</param>
/// <param name="EndTurn">The round End Turn button and its light.</param>
/// <param name="Stack">The interrupts waiting to resolve.</param>
/// <param name="Phases">The turn phases shown between the two sides.</param>
/// <param name="LifeChange">What shows when a side's life changes: the amount beside the life band and the band's flashes.</param>
internal sealed record BoardStyle(
    PanelStyle Panel,
    BorderStyle Borders,
    SlotOutline SlotOutline,
    PortraitRing PortraitRing,
    LifeBadge LifeBadge,
    ManaBadge ManaBadge,
    PileBadges PileBadges,
    CornerStyle Corners,
    CardStyle Card,
    ButtonStyle Button,
    ResultStyle Result,
    GlowStyle Glow,
    SleepStyle Sleep,
    FloatStyle Float,
    EndTurnStyle EndTurn,
    StackStyle Stack,
    TurnPhaseStyle Phases,
    LifeChangeStyle LifeChange);

/// <summary>
/// What shows when a side's life changes: "-3" or "+3" at the right of its life band, fading in, staying and
/// fading out, and the band's background flashing once for each point.
/// </summary>
/// <param name="FadeInSeconds">How long the amount takes to fade in.</param>
/// <param name="HoldSeconds">How long it then stays in full.</param>
/// <param name="FadeOutSeconds">How long it takes to fade out.</param>
/// <param name="TextSize">The size of the amount.</param>
/// <param name="Gap">The space between the band and the amount, in design pixels.</param>
/// <param name="LossColor">The colour of the amount and of the band's flashes when life is lost.</param>
/// <param name="GainColor">The colour of the amount and of the band's flashes when life is gained.</param>
/// <param name="FlashSeconds">How long one flash, lit and dark, takes.</param>
/// <param name="MinFlashSeconds">
/// The shortest a flash is made, so a big change stays readable: flashes speed up so that all of them fit in
/// <c>maxFlashSeconds</c>, but no further than this, and a change too big for that shows as many as fit.
/// </param>
/// <param name="MaxFlashSeconds">The most time all the flashes of one change may take.</param>
internal sealed record LifeChangeStyle(float FadeInSeconds, float HoldSeconds, float FadeOutSeconds, int TextSize, int Gap,
    Color LossColor, Color GainColor, float FlashSeconds, float MinFlashSeconds, float MaxFlashSeconds);

/// <summary>One of the turn's phases as it is shown.</summary>
/// <param name="Label">The words shown.</param>
/// <param name="During">The game's own turn state (<c>Play</c> or <c>Battle</c>) in which this phase is lit, or none if the game does nothing for this phase yet.</param>
internal sealed record TurnPhaseName(string Label, string? During);

/// <summary>The names of the turn phases, in the middle of the board between the two sides.</summary>
/// <param name="TextSize">The size of the names.</param>
/// <param name="Gap">The space between a name and the separator beside it, in design pixels.</param>
/// <param name="InactiveOpacityFraction">How strong the names of the phases that are not current are.</param>
/// <param name="PromptTextSize">The size of the words asking the player to discard, above their hand.</param>
/// <param name="BoxPadding">The space between the current phase's name and its outline box, sideways, in design pixels.</param>
/// <param name="BoxVerticalPadding">The space between the name's cap height and the box above and below it.</param>
/// <param name="BoxCorner">The radius of the box's corners.</param>
/// <param name="BoxWidth">The thickness of the box's line.</param>
/// <param name="BoxSeconds">About how long the box takes to move to the next phase.</param>
internal sealed record TurnPhaseStyle(int TextSize, int Gap, float InactiveOpacityFraction, int PromptTextSize,
    int BoxPadding, int BoxVerticalPadding, int BoxCorner, int BoxWidth, float BoxSeconds);

/// <summary>A soft light around a card or slot.</summary>
/// <param name="Size">How far it spreads, in design pixels.</param>
/// <param name="OpacityFraction">How strong it is next to the edge.</param>
/// <param name="LineWidth">The width of each ring of the glow.</param>
internal sealed record GlowStyle(int Size, float OpacityFraction, int LineWidth);

/// <summary>The looping animation drawn over a sleeping creature.</summary>
/// <param name="CycleSeconds">How long one loop takes.</param>
/// <param name="PopFraction">The part of a loop a piece takes to pop into view.</param>
/// <param name="FadeInSeconds">How long the icon takes to appear when a creature is cast.</param>
/// <param name="FadeOutSeconds">How long it takes to disappear when the turn ends.</param>
/// <param name="Scale">Shrinks or enlarges the whole icon, positions included.</param>
/// <param name="OpacityFraction">How solid the icon is when fully faded in.</param>
/// <param name="Pieces">The images, drawn in order.</param>
/// <param name="PopOvershootFraction">How far past its size an appearing piece grows.</param>
internal sealed record SleepStyle(float CycleSeconds, float PopFraction, float FadeInSeconds, float FadeOutSeconds,
    float Scale, float OpacityFraction, float PopOvershootFraction, SleepPiece[] Pieces);

/// <summary>One image of the sleep animation. Positions and sizes are in design pixels.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="X">How far right of the card's middle its middle sits.</param>
/// <param name="Y">How far below the card's middle its middle sits.</param>
/// <param name="Width">The width it is drawn at; the height keeps the image's shape.</param>
/// <param name="TiltDegrees">The clockwise turn.</param>
/// <param name="Bob">How far it floats up and down.</param>
/// <param name="PhaseFraction">Where in a loop its floating starts.</param>
/// <param name="AppearFraction">When in each loop it pops up. Left out for a piece that always shows.</param>
internal sealed record SleepPiece(
    string Image, float X, float Y, float Width, float TiltDegrees, float Bob, float PhaseFraction,
    float? AppearFraction = null);
/// <summary>Corner radii, in design pixels.</summary>
/// <param name="Card">A card's face.</param>
/// <param name="Slot">An empty slot.</param>
internal sealed record CornerStyle(int Card, int Slot);

/// <summary>A spell's animation, such as AppData/Effects/Fireball/Fireball.json. Sizes are design pixels.</summary>
/// <param name="FlightSeconds">How long the projectile takes to reach its target.</param>
/// <param name="ArcHeight">How far its path bows upward.</param>
/// <param name="StartSpeedFraction">The speed on leaving, as a part of the average; it rises steadily from there.</param>
/// <param name="Projectile">What flies.</param>
/// <param name="Trail">What it leaves behind.</param>
/// <param name="ExplosionSeconds">How long the burst at the target lasts.</param>
/// <param name="Bursts">The images that swell and fade at the target, drawn in order.</param>
/// <param name="Sparks">The pieces thrown outward.</param>
/// <param name="ElectricArc">Optional electrical discharge drawn between the hand and target.</param>
/// <param name="ImpactSound">Optional WAV file played when the spell hits.</param>
internal sealed record SpellEffect(
    float FlightSeconds, float ArcHeight, float StartSpeedFraction, ProjectileStyle? Projectile, TrailStyle? Trail,
    float ExplosionSeconds, BurstStyle[] Bursts, SparkStyle? Sparks, ElectricArcStyle? ElectricArc = null,
    string? ImpactSound = null)
{
    /// <summary>Checks the values the animation could not run with.</summary>
    /// <param name="file">The effect's path, named in the error.</param>
    /// <returns>This effect.</returns>
    /// <exception cref="InvalidDataException">A time is zero or less, or a length or gap in the electric arc is out of range.</exception>
    public SpellEffect Validate(string file) =>
        FlightSeconds <= 0 || ExplosionSeconds <= 0
            ? throw new InvalidDataException($"{file}: \"flightSeconds\" and \"explosionSeconds\" must be above 0.")
            : ElectricArc is not { } arc
        || (arc.SegmentLength > 0 && arc.ImpactBranches >= 0
            && arc.MinBranchGap >= 1 && arc.MaxBranchGap >= arc.MinBranchGap)
            ? this
            : throw new InvalidDataException(
                $"{file}: \"electricArc\" needs a segmentLength above 0, impactBranches of at least 0, "
                + "a minBranchGap of at least 1 and a maxBranchGap no smaller than it.");
}

/// <summary>A flickering discharge with a bright core and a colored halo.</summary>
/// <param name="LengthFraction">How much of the hand-to-target path the charge occupies.</param>
/// <param name="Width">Width of the luminous core in design pixels.</param>
/// <param name="ImpactRadius">How far the discharge reaches around the target.</param>
/// <param name="CoreColor">Color at the center of the discharge.</param>
/// <param name="GlowColor">Color around the core.</param>
/// <param name="FlickersPerSecond">How often the discharge takes a new shape.</param>
/// <param name="ImpactShrinkFraction">How much smaller the reach at the target is as it begins.</param>
/// <param name="ImpactBranches">How many branches spread from the target.</param>
/// <param name="ImpactAngleJitter">How unevenly they are spaced, as a part of the space between two.</param>
/// <param name="ImpactMinReachFraction">The shortest such branch, as a part of the reach.</param>
/// <param name="SegmentLength">About how long each straight piece is.</param>
/// <param name="SegmentJitterFraction">How far the joints wander along the line, as a part of a piece.</param>
/// <param name="MainSpreadWidths">How far the main strike strays sideways, in core widths.</param>
/// <param name="BranchSpreadWidths">The same for lighter strikes and branches.</param>
/// <param name="MaxSpreadFraction">The most any strike strays, as a part of its length.</param>
/// <param name="MinBranchGap">The fewest pieces from one branch to the next.</param>
/// <param name="MaxBranchGap">The most pieces from one branch to the next.</param>
/// <param name="BranchMinForwardFraction">The least a branch leans forward, as a part of its spread.</param>
/// <param name="BranchWidthFraction">A branch's width as a part of its parent's.</param>
/// <param name="BranchOpacityFraction">A branch's strength as a part of its parent's.</param>
/// <param name="OuterGlowWidths">The outer halo's width, in core widths.</param>
/// <param name="OuterGlowOpacityFraction">The outer halo's strength.</param>
/// <param name="InnerGlowWidths">The inner halo's width, in core widths.</param>
/// <param name="InnerGlowOpacityFraction">The inner halo's strength.</param>
/// <param name="BranchDepth">How many levels of branches the main strike can grow.</param>
internal sealed record ElectricArcStyle(
    float LengthFraction, float Width, float ImpactRadius, Color CoreColor, Color GlowColor,
    float FlickersPerSecond, float ImpactShrinkFraction, int ImpactBranches, float ImpactAngleJitter,
    float ImpactMinReachFraction, float SegmentLength, float SegmentJitterFraction, float MainSpreadWidths,
    float BranchSpreadWidths, float MaxSpreadFraction, int MinBranchGap, int MaxBranchGap,
    float BranchMinForwardFraction, float BranchWidthFraction, float BranchOpacityFraction,
    float OuterGlowWidths, float OuterGlowOpacityFraction, float InnerGlowWidths, float InnerGlowOpacityFraction,
    int BranchDepth = 1);

/// <summary>The flying part of a spell.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it leaves.</param>
/// <param name="EndSize">Its width as it arrives.</param>
/// <param name="TurnDegreesPerSecond">How fast it spins.</param>
/// <param name="AlignToFlight">Whether the sprite's right edge leads along the flight path.</param>
internal sealed record ProjectileStyle(
    string Image, float StartSize, float EndSize, float TurnDegreesPerSecond, bool AlignToFlight = false);

/// <summary>The trail behind a projectile.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of pieces.</param>
/// <param name="SpacingSeconds">How far apart in time they follow.</param>
/// <param name="Size">The width of the newest piece.</param>
/// <param name="SwayPixels">How far a piece drifts to either side.</param>
/// <param name="SwayStepRadians">How far the drift's swing advances from one piece to the next.</param>
/// <param name="RisePixels">How far a piece rises while it shows.</param>
/// <param name="StartSizeFraction">A piece's first width as a part of the size it grows to.</param>
/// <param name="TurnStepDegrees">How much further round each piece is turned than the one before.</param>
internal sealed record TrailStyle(
    string Image, int Count, float SpacingSeconds, float Size,
    float SwayPixels, float SwayStepRadians, float RisePixels, float StartSizeFraction, float TurnStepDegrees);

/// <summary>One swelling image of an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it appears.</param>
/// <param name="EndSize">Its width as it vanishes.</param>
/// <param name="DelaySeconds">How long after the impact it appears.</param>
/// <param name="TurnDegrees">How far it turns while it shows.</param>
/// <param name="GrowthPower">How sharply it swells at first: 1 is steady, higher is quicker.</param>
/// <param name="DurationSeconds">How long it shows, or zero to use the rest of the explosion.</param>
internal sealed record BurstStyle(
    string Image, float StartSize, float EndSize, float DelaySeconds, float TurnDegrees, float GrowthPower,
    float DurationSeconds = 0);

/// <summary>The sparks thrown out by an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of sparks.</param>
/// <param name="Distance">About how far they travel.</param>
/// <param name="Size">Their width as they start.</param>
/// <param name="MinReachFraction">The shortest flight, as a part of the distance.</param>
/// <param name="FallPixels">How far they drop by the end.</param>
/// <param name="FadeStagger">How much sooner each of six groups of sparks fades than the one before.</param>
/// <param name="MinSizeFraction">The smallest spark's width as a part of the size.</param>
/// <param name="SizeStepFraction">How much wider each of five sizes is than the one before.</param>
/// <param name="ShrinkFraction">How much of its width a spark loses by the end.</param>
internal sealed record SparkStyle(
    string Image, int Count, float Distance, float Size, float MinReachFraction, float FallPixels,
    float FadeStagger, float MinSizeFraction, float SizeStepFraction, float ShrinkFraction);

/// <summary>The name under each portrait.</summary>
/// <param name="NameTextSize">The name.</param>
/// <param name="LineHeight">The distance from one line to the next.</param>
/// <param name="CornerMargin">The space between the window's edges and the nearest ring or badge of a portrait, which sits in a corner.</param>
/// <param name="TopMargin">The space between the window's top edge and the opponent's name, which sits above its portrait, in place of the corner margin.</param>
/// <param name="GapBelowPortrait">From the bottom of the life badge to the centre of the name under it.</param>
/// <param name="NameInset">The extra space, in design pixels, between the window's top or bottom and each side's name, on top of the corner margin; the portrait moves with its name.</param>
internal sealed record PanelStyle(
    int NameTextSize,
    int LineHeight,
    int CornerMargin,
    int TopMargin,
    int GapBelowPortrait,
    int NameInset);

/// <summary>Border thicknesses.</summary>
/// <param name="Card">A card.</param>
/// <param name="Attacking">The attacking card.</param>
/// <param name="Hit">What took the hit.</param>
/// <param name="Button">A button.</param>
internal sealed record BorderStyle(
    int Card, int Attacking, int Hit, int Button);

/// <summary>
/// The band at the top of a portrait that shows its Mana: it curves with the coloured ring, centred on the
/// ring's middle line, with rounded ends. It looks like the life badge. Sizes are design pixels.
/// </summary>
/// <param name="Padding">The space between the text and each end of the band, in design pixels.</param>
/// <param name="VerticalPadding">The space between the number and each edge of the band across the ring; the band is as thick as the number's height plus twice this.</param>
/// <param name="CornerRadius">The radius of the band's corners, in design pixels.</param>
/// <param name="TextSize">The Mana's size.</param>
internal sealed record ManaBadge(int Padding, int VerticalPadding, int CornerRadius, int TextSize);

/// <summary>
/// The deck, discard and destroyed counts, shown either as one curved band on the left of the ring (Combined,
/// with the deck, discards and destroyed cards in rows from the top) or as three smaller
/// circles on the ring: the discards in the middle, the deck on the side nearer the life badge and the destroyed
/// cards on the other. The circles look like the life badge, scaled down.
/// </summary>
/// <param name="Combined">Whether to show the one band; false shows the three circles.</param>
/// <param name="VerticalPadding">The space between the first and last number and the band's ends, along the ring.</param>
/// <param name="CornerRadius">The radius of the band's corners.</param>
/// <param name="TextSize">The size of the numbers in the band.</param>
/// <param name="SizeFraction">Their size as a part of the life badge's.</param>
/// <param name="MiddleDegrees">Where the discard circle's centre is on the ring, in degrees clockwise from the bottom (90 is the left side).</param>
/// <param name="Gap">The space in design pixels between neighbouring numbers in the band, or circles, edge to edge.</param>
/// <param name="BoxGap">The space in design pixels, along the ring, between neighbouring boxes when each number has its own.</param>
/// <param name="ReservedDigits">How many digits wide the counters are made, so the column does not shift as numbers change.</param>
internal sealed record PileBadges(
    bool Combined, int VerticalPadding, int CornerRadius, int TextSize,
    float SizeFraction, float MiddleDegrees, int Gap, int BoxGap, int ReservedDigits);

/// <summary>
/// The circle at the bottom of a portrait that shows its life, centred on the coloured ring's middle line.
/// Sizes are design pixels.
/// </summary>
/// <param name="Radius">Half the band's thickness across the ring; the pile badges are sized from it.</param>
/// <param name="Padding">The space between the number and each end of the band.</param>
/// <param name="VerticalPadding">The space between the number and each edge of the band across the ring.</param>
/// <param name="CornerRadius">The radius of the band's corners.</param>
/// <param name="Fill">The circle's colour.</param>
/// <param name="Border">The border's colour.</param>
/// <param name="BorderWidth">The border's thickness.</param>
/// <param name="TextSize">The life total's size.</param>
/// <param name="TextColor">The life total's colour.</param>
internal sealed record LifeBadge(int Radius, int Padding, int VerticalPadding, int CornerRadius, Color Fill, Color Border, int BorderWidth, int TextSize, Color TextColor);

/// <summary>
/// The rings round a portrait: a coloured ring of the colours of whoever is in it, then a thin ring outside it.
/// </summary>
/// <param name="Width">The coloured ring's thickness in design pixels.</param>
/// <param name="OuterWidth">The outer ring's thickness in design pixels.</param>
/// <param name="OuterColor">The outer ring's colour.</param>
/// <param name="BlendFraction">How much of an arc is smeared into its neighbour where two colours meet, as a part of 1.</param>
/// <param name="Colors">The ring's colour for each colour name that has a frame in Card/Frames.json.</param>
/// <param name="GlowWidth">How far the active ring glows on either side in design pixels.</param>
/// <param name="GlowOpacityFraction">The active glow's opacity at the edge.</param>
/// <param name="GlowRotationSeconds">How long the glow takes to circle the portrait.</param>
internal sealed record PortraitRing(
    int Width, int OuterWidth, Color OuterColor, float BlendFraction, Dictionary<string, Color> Colors,
    int GlowWidth = 12, float GlowOpacityFraction = 1f, float GlowRotationSeconds = 1.6f);

/// <summary>
/// The outline of an empty slot: a dashed line a set number of screen pixels thick, so that it stays thin
/// and sharp however large the window is. Unlike other sizes, these are screen pixels, not design pixels.
/// </summary>
/// <param name="Width">The line's thickness in screen pixels.</param>
/// <param name="Dash">The length of each dash in screen pixels.</param>
/// <param name="Gap">The space between dashes in screen pixels.</param>
internal sealed record SlotOutline(int Width, float Dash, float Gap);

/// <summary>
/// The face of a card, from the top: an accent bar, the type and cost, the name, what a spell does, and
/// along the bottom a creature's attack and defense. Sizes are design pixels.
/// </summary>
/// <param name="InsetFraction">The side margin as a part of the card's width.</param>
/// <param name="AccentTop">How far down the accent bar is.</param>
/// <param name="AccentThickness">The bar's height.</param>
/// <param name="TypeTop">How far down the type line starts.</param>
/// <param name="DetailTextSize">The type line, description and state label.</param>
/// <param name="DetailLineHeight">The distance between those lines.</param>
/// <param name="NameTextSize">The name, and the attack and defense.</param>
/// <param name="NameLineHeight">The distance between name lines.</param>
/// <param name="NameLines">The most lines a name wraps to.</param>
/// <param name="DescriptionLines">The most lines of description.</param>
/// <param name="BottomMargin">The space under the bottom line.</param>
/// <param name="TypeGap">Extra space between the type line and the name.</param>
/// <param name="DescriptionGap">Extra space between the room for the name and a spell's description.</param>
/// <param name="ReadySizeReduction">How much smaller the ready label is than the detail text.</param>
/// <param name="ReadyDrop">How far below the bottom line the ready label sits.</param>
internal sealed record CardStyle(
    float InsetFraction, int AccentTop, int AccentThickness, int TypeTop, int DetailTextSize,
    int DetailLineHeight, int NameTextSize, int NameLineHeight, int NameLines, int DescriptionLines,
    int BottomMargin, int TypeGap, int DescriptionGap, int ReadySizeReduction, int ReadyDrop);
/// <summary>The words on a button.</summary>
/// <param name="TextSize">The text size.</param>
/// <param name="TextMargin">The space kept clear on each side.</param>
internal sealed record ButtonStyle(int TextSize, int TextMargin);

/// <summary>How the stack of interrupts is shown, in the middle of the board.</summary>
/// <param name="CardWidth">The width of a card on the stack.</param>
/// <param name="CardHeight">The height of a card on the stack.</param>
/// <param name="Step">How far each card is from the one under it.</param>
internal sealed record StackStyle(int CardWidth, int CardHeight, int Step);

/// <summary>The round End Turn button.</summary>
/// <param name="TextSize">The size of the two lines of words.</param>
/// <param name="LineHeight">The distance between the two lines.</param>
/// <param name="BorderWidth">The thickness of the circle's line.</param>
/// <param name="DimmedOpacityFraction">How strongly the button shows when it is dimmed.</param>
/// <param name="LightSeconds">How long the light takes to go once round.</param>
/// <param name="LightSegments">How many pieces make up the light and its tail.</param>
/// <param name="LightStepDegrees">The angle between pieces.</param>
/// <param name="LightSize">The size of a piece.</param>
/// <param name="LightGap">The space between the circle and the light.</param>
internal sealed record EndTurnStyle(
    int TextSize, int LineHeight, int BorderWidth, float DimmedOpacityFraction, float LightSeconds,
    int LightSegments, float LightStepDegrees, int LightSize, int LightGap);

/// <summary>The end of game overlay.</summary>
/// <param name="OverlayOpacityFraction">How strongly the board is shaded.</param>
/// <param name="TitleTextSize">The Victory or Defeat heading.</param>
/// <param name="TitleRise">How far the heading sits above the middle.</param>
/// <param name="ReasonTextSize">The line saying why.</param>
internal sealed record ResultStyle(
    float OverlayOpacityFraction, int TitleTextSize, int TitleRise, int ReasonTextSize);

/// <summary>The board's colours.</summary>
/// <param name="Background">Behind everything.</param>
/// <param name="OpponentHalf">The top half.</param>
/// <param name="PlayerHalf">The bottom half.</param>
/// <param name="Slot">The border of an empty slot.</param>
/// <param name="Card">The colours of cards.</param>
/// <param name="Attacking">The border of the attacking card.</param>
/// <param name="Hit">The border of what took the hit.</param>
/// <param name="Glow">The glow around a hovered or dragged card and a slot ready to take it.</param>
/// <param name="Text">Words on the board.</param>
/// <param name="Button">A button's face.</param>
/// <param name="ButtonText">A button's words and border.</param>
/// <param name="Overlay">The shade over a finished game.</param>
/// <param name="OverlayText">Words on the shade.</param>
/// <param name="Shadow">Under a card being dragged.</param>
/// <param name="Bars">The bars round the board where the window is of another shape.</param>
/// <param name="ZoomGlow">The glow round an enlarged card.</param>
internal sealed record BoardColors(
    Color Background,
    Color OpponentHalf,
    Color PlayerHalf,
    Color Slot,
    CardColors Card,
    Color Attacking,
    Color Hit,
    Color Glow,
    Color Text,
    Color Button,
    Color ButtonText,
    Color Overlay,
    Color OverlayText,
    Color Shadow,
    Color Bars,
    Color ZoomGlow);

/// <summary>The colours of cards.</summary>
/// <param name="Face">A card's face.</param>
/// <param name="Spent">The face of a creature that cannot attack yet.</param>
/// <param name="Dimmed">The face of a card that cannot be cast, or was just destroyed.</param>
/// <param name="Edge">A card's edge.</param>
/// <param name="Text">The name and numbers.</param>
/// <param name="Muted">The description, and the words of a dimmed card.</param>
/// <param name="CreatureAccent">A creature's bar and type line.</param>
/// <param name="SpellAccent">A spell's bar and type line.</param>
/// <param name="Ready">The edge and label of a creature that can attack.</param>
/// <param name="Selected">The edge and bar of the card being dragged.</param>
/// <param name="Damaged">The defense of a damaged creature.</param>
/// <param name="Boosted">The defense of a creature with more than printed.</param>
internal sealed record CardColors(
    Color Face, Color Spent, Color Dimmed, Color Edge, Color Text, Color Muted,
    Color CreatureAccent, Color SpellAccent, Color Ready, Color Selected, Color Damaged, Color Boosted);

/// <summary>Sizes and positions on the board, in design pixels.</summary>
/// <param name="OpponentFraction">The part of the board's height, from the top, that is the opponent's side; the player has the rest.</param>
/// <param name="SlotWidth">The width of a slot.</param>
/// <param name="SlotHeight">The height of a slot.</param>
/// <param name="SlotGap">The space between slots.</param>
/// <param name="HandShownFraction">How much of a card in hand shows at the window's lower edge.</param>
/// <param name="HandRaisedMargin">The space under a card raised to be read.</param>
/// <param name="HandHoverWidth">The width in screen pixels, whatever the window size, a card in hand grows to while it is raised.</param>
/// <param name="HandHoverHeight">The height in screen pixels a raised card in hand grows to.</param>
/// <param name="ZoomWidth">The width in screen pixels of the enlarged card shown on a right click.</param>
/// <param name="ZoomHeight">The height in screen pixels of the enlarged card.</param>
/// <param name="ZoomDimFraction">How much the window behind the enlarged card is darkened, 0 to 1.</param>
/// <param name="HandFanDegrees">How far, in degrees, each card in hand is turned more than its neighbour towards the middle, so the hand fans out; 0 lays the cards flat.</param>
/// <param name="HandFanDrop">How far a card sits lower, in design pixels, for each step of its distance from the middle of the hand, squared, so the fan curves; the cards at the ends are lowest.</param>
/// <param name="HandFullCount">The number of cards in hand that together, with the gap between them, are as wide as the row of slots; each card is that size, in a slot's proportions, however many are in hand, and a hand with fewer is centred under the slots.</param>
/// <param name="CompactHand">True to show cards in hand, until raised, as the simpler card of <c>compact</c> in the frames file: name, cost, rules and numbers only.</param>
/// <param name="HandGap">The space between cards in a hand when nothing needs to be shown; the most that cards are spread.</param>
/// <param name="HandMinSpreadFraction">The least a hand is spread, as a fraction of its full spread, however little of each card the sort needs shown, so it always reads as a fan; 1 turns sort-based overlap off.</param>
/// <param name="HandVisiblePadding">The extra space kept beyond whatever the hand is sorted by, so it is plainly visible when cards overlap, in design pixels.</param>
/// <param name="OpponentCastX">Where the opponent's spells leave from, across.</param>
/// <param name="OpponentCastY">Where the opponent's spells leave from, down.</param>
/// <param name="SidePanelWidth">The width of that column.</param>
/// <param name="PortraitSize">The width and height of a portrait.</param>
/// <param name="EndTurnButton">The End Turn button, in the window's lower right corner.</param>
/// <param name="HandSortButton">The small round button that sorts the player's hand.</param>
/// <param name="PlayAgainButton">The Play Again button.</param>
internal sealed record BoardLayout(
    float OpponentFraction,
    int SlotWidth,
    int SlotHeight,
    int SlotGap,
    float HandShownFraction,
    int HandRaisedMargin,
    int HandHoverWidth,
    int HandHoverHeight,
    int ZoomWidth,
    int ZoomHeight,
    float ZoomDimFraction,
    float HandFanDegrees,
    float HandFanDrop,
    int HandFullCount,
    bool CompactHand,
    int HandGap,
    float HandMinSpreadFraction,
    int HandVisiblePadding,
    int OpponentCastX,
    int OpponentCastY,
    int SidePanelWidth,
    int PortraitSize,
    EndTurnButtonBox EndTurnButton,
    HandSortButtonBox HandSortButton,
    ButtonBox PlayAgainButton);

/// <summary>The two controls that sort the player's hand, at the bottom of the screen, ending left of where the hand starts: the current sort's name, left-justified, which sorts again, and, right of it, an arrow that picks the direction.</summary>
/// <param name="Height">The height of both controls, and the width of the arrow's space, in design pixels.</param>
/// <param name="OffsetX">The space between the arrow and the left edge of the first player slot, which is the hand's left edge.</param>
/// <param name="BottomMargin">The space between the controls and the bottom of the screen, in design pixels.</param>
/// <param name="Gap">The space between the sort name's button and the arrow, in design pixels.</param>
/// <param name="TextSize">The size of the sort button's text.</param>
/// <param name="Padding">The space either side of the sort name, which a click must hit.</param>
/// <param name="TriangleSize">The width of the arrow, in design pixels.</param>
/// <param name="Order">
/// The sort keys, in order: <c>Name</c>, <c>Color</c>, <c>Cost</c>, <c>Type</c>, <c>Attack</c>, <c>Defense</c> and
/// <c>Rarity</c>. Each click of the sort button sorts by the next key first, with Name and then the rest, in this order, settling ties;
/// the control then shows that key's name, in capitals.
/// </param>
internal sealed record HandSortButtonBox(int Height, int OffsetX, int BottomMargin, int Gap, int TextSize, int Padding,
    int TriangleSize, string[] Order)
{
    /// <summary>Checks that the order names at least one key, and only keys the hand can be sorted by.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The order is empty or names an unknown key.</exception>
    public HandSortButtonBox Validate(string file)
    {
        if (Order.Length == 0)
            throw new InvalidDataException($"{file}: layout.handSortButton.order must name at least one key.");

        string? unknown = Order.FirstOrDefault(key => !HandSort.Keys.Contains(key));
        return unknown is null
            ? this
            : throw new InvalidDataException(
                $"{file}: layout.handSortButton.order has \"{unknown}\"; the keys are {string.Join(", ", HandSort.Keys)}.");
    }
}

/// <summary>The End Turn button: its size; it sits in the window's lower right corner, a corner margin from the edges.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record EndTurnButtonBox(int Width, int Height);

/// <summary>The area of a button.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record ButtonBox(int X, int Y, int Width, int Height)
{
    /// <summary>The area as a rectangle.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The pauses that make the game easy to follow.</summary>
/// <param name="OpponentActionSeconds">Before each of the computer's actions.</param>
/// <param name="AttackSeconds">Before each attack.</param>
/// <param name="HandRaiseSeconds">How long a card in hand takes to rise or go back.</param>
/// <param name="StackSeconds">How long the stack waits after the latest interrupt before the newest one resolves.</param>
internal sealed record BoardTiming(
    float OpponentActionSeconds, float AttackSeconds, float HandRaiseSeconds, float StackSeconds);

/// <summary>Words shown on the board. Names in {braces} are filled in by the game.</summary>
/// <param name="Life">A side's life.</param>
/// <param name="ManaWell">A side's Mana Well.</param>
/// <param name="Mana">Mana left and the well, when casting spends mana.</param>
/// <param name="Deck">Cards left in a deck.</param>
/// <param name="Discard">Cards in a discard pile.</param>
/// <param name="Destroyed">Cards destroyed.</param>
/// <param name="EndTurn">The End Turn button, its two lines split by a line break.</param>
/// <param name="Phases">The turn's phases in order, as shown between the two sides.</param>
/// <param name="PhaseSeparator">What is shown between neighbouring phases.</param>
/// <param name="DiscardPrompt">What asks the player to discard down to the hand size.</param>
/// <param name="PlayAgain">The Play Again button.</param>
/// <param name="NextBattle">The button after a win with another opponent waiting.</param>
/// <param name="CreatureType">A creature card's type line.</param>
/// <param name="SpellType">A spell card's type line.</param>
/// <param name="Stats">A creature's attack, written before its defense.</param>
/// <param name="DamageSummary">What a damaging spell card says it does.</param>
/// <param name="BonusSummary">What a defensive spell card says it does.</param>
/// <param name="Ready">The label on a creature that can attack.</param>
/// <param name="Victory">The heading when the player wins.</param>
/// <param name="Defeat">The heading when the player loses.</param>
/// <param name="OutOfLife">Why a side lost its life.</param>
/// <param name="OutOfCards">Why a side lost by running out of cards.</param>
/// <param name="LifeLoss">The amount shown beside a life band when life is lost; <c>{amount}</c> is how much.</param>
/// <param name="LifeGain">The same when life is gained.</param>
/// <param name="Ellipsis">What ends a line of words cut short.</param>
/// <param name="FrameSubtype">A creature's type line when it has a subtype: <c>{type}</c> and <c>{subtype}</c>.</param>
/// <param name="SubtypeUppercase">True to show the subtype in capitals.</param>
/// <param name="SortLabels">What the sort button shows for each sort key.</param>
internal sealed record BoardText(
    string Life,
    string ManaWell,
    string Mana,
    string Deck,
    string Discard,
    string Destroyed,
    string EndTurn,
    string LifeLoss,
    string LifeGain,
    string Ellipsis,
    TurnPhaseName[] Phases,
    string PhaseSeparator,
    string DiscardPrompt,
    string PlayAgain,
    string NextBattle,
    string CreatureType,
    string SpellType,
    string Stats,
    string DamageSummary,
    string BonusSummary,
    string Ready,
    string Victory,
    string Defeat,
    string OutOfLife,
    string OutOfCards,
    string HealSummary,
    string DrawSummary,
    string ManaSummary,
    string FrameCreature,
    string FrameRitual,
    string FrameInterrupt,
    string FrameCharm,
    string FrameRelic,
    string FrameSubtype,
    bool SubtypeUppercase,
    Dictionary<string, string> SortLabels);

/// <summary>A line of words on a card frame, in frame units.</summary>
/// <param name="X">The left edge, or the middle for a number that is centred.</param>
/// <param name="Y">The baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="MaxWidth">The width the words shrink to fit; zero for no limit.</param>
internal sealed record FrameLine(float X, float Y, float Size, float MaxWidth = 0);

/// <summary>Where a card's rules text goes on a frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The first baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="LineHeight">The distance between baselines.</param>
/// <param name="MaxWidth">The width of a full line.</param>
/// <param name="CutoutX">The left edge of the notch in the frame's lower right corner.</param>
/// <param name="CutoutTop">The top of that notch.</param>
/// <param name="CutoutGap">The space kept clear beside the notch.</param>
internal sealed record FrameRules(
    float X, float Y, float Size, float LineHeight, float MaxWidth, float CutoutX, float CutoutTop, float CutoutGap);

/// <summary>AppData/Card/Rarities.json</summary>
/// <param name="OutlineWidth">The width of a set icon's outline, as a fraction of the icon's width.</param>
/// <param name="GlowRadius">How far a glow reaches from a set icon's edge, as a fraction of the icon's width.</param>
/// <param name="Rarities">
/// The official rarities, from the most common to the rarest. A card's <c>rarity</c> must name one of them, and a
/// rarity ranks above those before it in this list.
/// </param>
internal sealed record RaritySettings(float OutlineWidth, float GlowRadius, RarityStyle[] Rarities)
{
    /// <summary>Checks that there are rarities, each named once, with sensible numbers.</summary>
    /// <param name="file">The file, used in the error message.</param>
    /// <returns>This list.</returns>
    /// <exception cref="InvalidDataException">The list is empty, or a name is repeated or empty, or a number is out of range.</exception>
    public RaritySettings Validate(string file) =>
        Rarities.Length > 0 && Rarities.All(rarity => !string.IsNullOrWhiteSpace(rarity.Name) && rarity.Gradient is >= 0 and <= 1)
            && Rarities.Select(rarity => rarity.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Rarities.Length
            && OutlineWidth >= 0 && GlowRadius >= 0
            ? this
            : throw new InvalidDataException(
                $"{file} must list at least one rarity, each named once, with a gradient from 0 to 1, and no negative outlineWidth or glowRadius.");
}

/// <summary>One rarity, and how a set icon looks on a card of that rarity.</summary>
/// <param name="Name">The rarity's name, which a card's <c>rarity</c> uses.</param>
/// <param name="Color">The colour the set icon is filled with.</param>
/// <param name="Outline">The colour of a thin line just inside the icon's edge; none if the icon has no outline.</param>
/// <param name="Gradient">How much the fill lightens at the top and darkens at the bottom, 0 for a flat colour to 1.</param>
/// <param name="Glow">The colour of a glow around the icon; none if it has no glow.</param>
internal sealed record RarityStyle(string Name, Color Color, Color? Outline = null, float Gradient = 0, Color? Glow = null);

/// <summary>AppData/Card/Library.json: where the cards of the game are kept.</summary>
/// <param name="SetFolder">The folder of the sets, each in a folder of its own with its art: <c>Set/&lt;Name&gt;/&lt;Name&gt;.json</c>.</param>
/// <param name="OwnerFolders">
/// The folders of those that own their own cards, each in a folder of its own: <c>Mob/&lt;Name&gt;/&lt;Name&gt;.json</c>,
/// with a "cards" list.
/// </param>
/// <param name="ArtExtension">The file type of a card's art, with its dot, such as <c>.png</c>.</param>
internal sealed record LibrarySettings(string SetFolder, string[] OwnerFolders, string ArtExtension)
{
    /// <summary>Checks that the folders are named and the extension starts with a dot.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A folder is not named, or the extension has no dot.</exception>
    public LibrarySettings Validate(string file) =>
        !string.IsNullOrWhiteSpace(SetFolder) && OwnerFolders.All(folder => !string.IsNullOrWhiteSpace(folder))
        && ArtExtension.Length > 1 && ArtExtension[0] == '.'
            ? this
            : throw new InvalidDataException(
                $"{file}: \"setFolder\" and each of \"ownerFolders\" must be named, and \"artExtension\" must start with a dot.");
}

/// <summary>The coloured card frames and where words go on them. Positions are in frame units.</summary>
/// <param name="Width">The frame image's width in frame units.</param>
/// <param name="Height">The frame image's height in frame units.</param>
/// <param name="TextColor">The colour of words on a frame.</param>
/// <param name="DamagedColor">A creature's defense after damage.</param>
/// <param name="BoostedColor">A creature's defense after a bonus.</param>
/// <param name="SpentTint">Multiplies a sleeping card's colours.</param>
/// <param name="DimmedTint">Multiplies the colours of a card that cannot be cast.</param>
/// <param name="BlockedCostColor">The background of the cost circle of a card in hand that cannot be played.</param>
/// <param name="Frames">The frame image file for each colour name.</param>
/// <param name="Name">The card's name.</param>
/// <param name="Cost">The cost, centred in its circle.</param>
/// <param name="Type">The type line.</param>
/// <param name="Rules">The rules text.</param>
/// <param name="Stats">The attack and defense, centred.</param>
/// <param name="ArtWindow">Where a card's art goes: the frame's picture window. The art fills it, cut at the sides or the top and bottom to fit.</param>
/// <param name="Notch">The notch for a creature's numbers, which a spell's card fills in.</param>
/// <param name="CostDisc">The disc and digit of a cost on a full card.</param>
/// <param name="GlowColors">The colour of the glow round a card in hand that can be played, for each colour name that has a frame.</param>
/// <param name="SetIcon">Where the card's set icon goes, at the right of the type bar.</param>
/// <param name="LargeRules">How much bigger the rules text is on a hovered or enlarged card.</param>
/// <param name="Compact">Where the name, rules and numbers go on the simpler card of the hand view.</param>
internal sealed record CardFrameSettings(
    float Width,
    float Height,
    Color TextColor,
    Color DamagedColor,
    Color BoostedColor,
    Color SpentTint,
    Color DimmedTint,
    Color BlockedCostColor,
    Dictionary<string, string> Frames,
    Dictionary<string, Color> GlowColors,
    FrameLine Name,
    FrameLine Cost,
    FrameLine Type,
    FrameRules Rules,
    FrameLine Stats,
    FrameIcon SetIcon,
    FrameLargeRules LargeRules,
    FrameWindow ArtWindow,
    FrameNotch Notch,
    FrameCostDisc CostDisc,
    FrameCompact Compact);

/// <summary>The cost circle of a full card, whose size and place follow from the cost's own size in frame units.</summary>
/// <param name="RadiusFraction">The radius of the dark disc shown when the card cannot be played, as a part of the cost's size.</param>
/// <param name="RiseFraction">How far above the cost's baseline the disc's middle is, as a part of the cost's size.</param>
/// <param name="TextDropFraction">How far below the cost's baseline the digit is centred, as a part of the cost's size.</param>
internal sealed record FrameCostDisc(float RadiusFraction, float RiseFraction, float TextDropFraction);

/// <summary>
/// The notch in a frame's rules box that holds a creature's attack and defense, which a spell has no use for and has
/// filled in. All in frame units.
/// </summary>
/// <param name="SampleX">Across, where the rules box's colour is read from the frame.</param>
/// <param name="SampleY">Down, where the rules box's colour is read from the frame.</param>
/// <param name="Left">The notch's left edge.</param>
/// <param name="Right">The notch's right edge.</param>
/// <param name="Top">The notch's top edge.</param>
/// <param name="Bottom">The notch's bottom edge.</param>
/// <param name="CornerRadius">The radius of the filled-in corners.</param>
internal sealed record FrameNotch(float SampleX, float SampleY, float Left, float Right, float Top, float Bottom,
    float CornerRadius);

/// <summary>The picture window of a full card's frame, where a card's art goes, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record FrameWindow(float X, float Y, float Width, float Height);

/// <summary>How the rules text grows on a hovered or enlarged card, whose frame is drawn much larger than on the board.</summary>
/// <param name="Scale">What the text size and the distance between lines are multiplied by.</param>
/// <param name="LastBaseline">
/// The lowest baseline the text may reach, in frame units. If the text would go below it, it is drawn smaller, down to
/// its usual size, until it fits.
/// </param>
internal sealed record FrameLargeRules(float Scale, float LastBaseline);

/// <summary>Where a set's icon goes on a full card's frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Size">The width and height.</param>
internal sealed record FrameIcon(float X, float Y, float Size);

/// <summary>
/// The card of the hand view: the frame without its picture window, so shorter than the full card. The frame image is
/// cut at <c>cuts</c> (frame units down the image) into four bands: the top is kept, a thin band below the name is
/// stretched to make room for the name's lines, the line under the name is kept, the picture window is left out, and the
/// type bar, the rules box with its notch, and the bottom are kept. The rules text and the numbers sit where they do on
/// a full card, moved up with their bands.
/// </summary>
/// <param name="Cuts">Ten heights down the frame image, making nine bands: kept, stretched for the name, kept (the line
/// under the name), left out (the picture window), kept, stretched for the type, kept, stretched for the rules, kept (with
/// the notch).</param>
/// <param name="TypeExtra">How much taller the stretched type band is made, in frame units.</param>
/// <param name="RulesExtra">How much taller the stretched rules band is made, in frame units.</param>
/// <param name="Name">The first line of the name; its <c>Y</c> is a baseline in the new card.</param>
/// <param name="NameLineHeight">The distance between the name's baselines.</param>
/// <param name="NameLines">The lines the name has room for; the card always has room for all of them.</param>
/// <param name="CostSize">The size of the cost's digit, which is centred in its circle.</param>
/// <param name="CostRadius">The radius of the cost's circle, in frame units, which is drawn over the frame's own.</param>
/// <param name="CostMargin">The space, in design pixels, between the circle and the card's top and right edges.</param>
/// <param name="NameFirstLineCharacters">The most characters, spaces included, on the name's first line; the rest of the name follows on the second.</param>
/// <param name="Type">The type line: <c>X</c>, the size and the width it is cut short at with "..."; it is centred up and down between the frame's lines above and below it, so <c>Y</c> is not used.</param>
/// <param name="TypeBarTop">The height, on the full frame, of the lower edge of the line above the type.</param>
/// <param name="TypeBarBottom">The height, on the full frame, of the upper edge of the line below the type.</param>
/// <param name="Rules">The rules text: <c>Y</c> is its first baseline on the new card, which has its own size and spacing.</param>
/// <param name="RulesLines">The most lines of rules text; more are cut short with "...".</param>
/// <param name="Stats">The attack and defense, centred on <c>X</c>, on a baseline <c>Y</c> on the new card, with their own size.</param>
/// <param name="CostCoverOffset">How far left of the frame's own cost circle, in frame units, the header's plain colour is read from, to cover that circle.</param>
internal sealed record FrameCompact(
    float[] Cuts, float TypeExtra, float RulesExtra, FrameLine Name, float NameLineHeight, int NameLines, int NameFirstLineCharacters, float CostSize, float CostRadius, float CostMargin, FrameLine Type,
    float TypeBarTop, float TypeBarBottom, FrameRules Rules, int RulesLines, FrameLine Stats, float CostCoverOffset);
