// 261203_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;

namespace TheLichKing.Scenes;

/// <summary>
/// One playing of a spell's effect from the card to its target.
/// What it looks like comes from the effect file the card names.
/// </summary>
/// <param name="effect">The effect's settings.</param>
/// <param name="from">Where the card was, in design pixels.</param>
/// <param name="to">The middle of the target.</param>
/// <param name="texture">Gets an image by its path inside AppData.</param>
/// <param name="impactSound">A shared sound played once at impact.</param>
internal sealed class SpellAnimation(SpellEffect effect, Vector2 from, Vector2 to, Func<string, Texture2D> texture,
    SoundEffect? impactSound)
{
    private float _time;

    /// <summary>True once the projectile has reached its target.</summary>
    public bool Impacted => _time >= effect.FlightSeconds;

    /// <summary>True once nothing is left to show.</summary>
    public bool Finished => _time >= effect.FlightSeconds + effect.ExplosionSeconds;

    /// <summary>Moves the animation forward.</summary>
    /// <param name="elapsed">Time since the previous call.</param>
    public void Advance(TimeSpan elapsed)
    {
        float previous = _time;
        _time += (float)elapsed.TotalSeconds;
        if (previous < effect.FlightSeconds && Impacted)
            impactSound?.Play();
    }

    /// <summary>Draws the current frame.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="pixel">The board's white pixel texture for electrical arcs.</param>
    public void Draw(SpriteBatch sprites, Texture2D pixel)
    {
        if (Finished)
            return;

        if (effect.ElectricArc is { } arc)
            DrawElectricArc(sprites, pixel, arc);

        DrawTrail(sprites);
        if (!Impacted)
            DrawFlight(sprites);
        else
            DrawExplosion(sprites);
    }

    /// <summary>Where the projectile is at a time in its flight: gathering speed along an arc.</summary>
    /// <param name="time">Seconds since the spell was cast.</param>
    /// <returns>The point in design pixels.</returns>
    private Vector2 Position(float time)
    {
        float part = Math.Clamp(time / effect.FlightSeconds, 0, 1);
        float eased = part * (effect.StartSpeedFraction + (1 - effect.StartSpeedFraction) * part);
        return Vector2.Lerp(from, to, eased) - new Vector2(0, effect.ArcHeight * MathF.Sin(eased * MathF.PI));
    }

    /// <summary>Draws the trail, including smoke left behind after the projectile hits.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    private void DrawTrail(SpriteBatch sprites)
    {
        if (effect.Trail is not { SpacingSeconds: > 0 } trail)
            return;

        int lastEmission = (int)(Math.Min(_time, effect.FlightSeconds) / trail.SpacingSeconds);
        // Oldest first, so that newer pieces lie on top.
        for (int i = Math.Max(0, lastEmission - trail.Count); i < lastEmission; i++)
        {
            float when = i * trail.SpacingSeconds;
            float age = (_time - when) / ((trail.Count + 1) * trail.SpacingSeconds);
            if (age >= 1)
                continue;

            var drift = new Vector2(MathF.Sin(i * trail.SwayStepRadians) * trail.SwayPixels * age, -trail.RisePixels * age);
            Sprite(sprites, trail.Image, Position(when) + drift,
                trail.Size * (trail.StartSizeFraction + (1 - trail.StartSizeFraction) * age), i * trail.TurnStepDegrees, (1 - age) * (1 - age));
        }
    }

    /// <summary>Draws the projectile at the head of the trail.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    private void DrawFlight(SpriteBatch sprites)
    {
        if (effect.Projectile is not { } ball)
            return;

        float size = MathHelper.Lerp(ball.StartSize, ball.EndSize, _time / effect.FlightSeconds);
        float angle = ball.TurnDegreesPerSecond * _time;
        Vector2 centre = Position(_time);
        if (ball.AlignToFlight)
        {
            Vector2 direction = Position(_time + 0.005f) - Position(_time - 0.005f);
            angle += MathHelper.ToDegrees(MathF.Atan2(direction.Y, direction.X));
        }

        Sprite(sprites, ball.Image, centre, size, angle, 1);
    }

    /// <summary>Draws the bursts and flying sparks at the target.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    private void DrawExplosion(SpriteBatch sprites)
    {
        float since = _time - effect.FlightSeconds;
        foreach (BurstStyle burst in effect.Bursts)
        {
            float duration = burst.DurationSeconds > 0
                ? burst.DurationSeconds
                : effect.ExplosionSeconds - burst.DelaySeconds;
            float part = (since - burst.DelaySeconds) / duration;
            if (part is < 0 or >= 1)
                continue;

            // Swells quickly, then slows while it fades.
            float grown = 1 - MathF.Pow(1 - part, burst.GrowthPower);
            Sprite(sprites, burst.Image, to, MathHelper.Lerp(burst.StartSize, burst.EndSize, grown),
                burst.TurnDegrees * part, (1 - part) * (1 - part));
        }

        if (effect.Sparks is not { } sparks)
            return;

        float flown = since / effect.ExplosionSeconds;
        for (int i = 0; i < sparks.Count; i++)
        {
            // The golden angle avoids evenly spaced spokes when the spark count changes.
            float angle = i * 2.399963f;
            float reach = sparks.Distance
                * (sparks.MinReachFraction + (1 - sparks.MinReachFraction) * ((i * 13 % 23) / 22f))
                * (1 - (1 - flown) * (1 - flown));
            var drift = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
            float opacity = Math.Clamp(1 - flown * (1 + sparks.FadeStagger * (i % 6)), 0, 1);
            Sprite(sprites, sparks.Image, to + drift + new Vector2(0, sparks.FallPixels * flown * flown),
                sparks.Size * (sparks.MinSizeFraction + sparks.SizeStepFraction * (i % 5))
                    * (1 - sparks.ShrinkFraction * flown),
                MathHelper.ToDegrees(angle), opacity);
        }
    }

    /// <summary>Draws a traveling charge or a full-length strike, with a discharge at impact.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="pixel">A white pixel texture to draw lines with.</param>
    /// <param name="arc">How the discharge looks.</param>
    private void DrawElectricArc(SpriteBatch sprites, Texture2D pixel, ElectricArcStyle arc)
    {
        float afterImpact = Impacted ? (_time - effect.FlightSeconds) / effect.ExplosionSeconds : 0;
        float fade = 1 - afterImpact;
        float opacity = fade * fade;
        // Hold each shape for a few frames so the branches are readable while they flicker.
        var random = new Random((int)(_time * arc.FlickersPerSecond));
        if (!Impacted || arc.LengthFraction >= 1)
        {
            float head = Math.Min(1, _time / effect.FlightSeconds);
            DrawJaggedLine(sprites, pixel, Vector2.Lerp(from, to, Math.Max(0, head - arc.LengthFraction)),
                Vector2.Lerp(from, to, head), arc, random, opacity, Math.Clamp(arc.BranchDepth, 0, 2));
        }

        if (!Impacted)
            return;

        float radius = arc.ImpactRadius * (1 - fade * fade * arc.ImpactShrinkFraction);
        for (int i = 0; i < arc.ImpactBranches; i++)
        {
            float angle = (i + random.NextSingle() * arc.ImpactAngleJitter) * MathHelper.TwoPi / arc.ImpactBranches;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            Vector2 end = to + direction * (radius
                * (arc.ImpactMinReachFraction + random.NextSingle() * (1 - arc.ImpactMinReachFraction)));
            DrawJaggedLine(sprites, pixel, to, end, arc, random, opacity, 1);
        }
    }

    /// <summary>Draws a jagged line with both endpoints locked in place.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="pixel">A white pixel texture to draw lines with.</param>
    /// <param name="start">One end.</param>
    /// <param name="end">The other end.</param>
    /// <param name="arc">How the discharge looks.</param>
    /// <param name="random">The source of the jagged shape.</param>
    /// <param name="opacity">How solid the line is, from 0 to 1.</param>
    /// <param name="branchDepth">How many levels of side branches it may grow.</param>
    private static void DrawJaggedLine(SpriteBatch sprites, Texture2D pixel, Vector2 start, Vector2 end,
        ElectricArcStyle arc, Random random, float opacity, int branchDepth)
    {
        Vector2 span = end - start;
        float length = span.Length();
        if (length < 1)
            return;

        var normal = new Vector2(-span.Y, span.X) / length;
        int segments = Math.Max(2, (int)MathF.Ceiling(length / arc.SegmentLength));
        float spread = Math.Min(arc.Width * (branchDepth == 2 ? arc.MainSpreadWidths : arc.BranchSpreadWidths),
            length * arc.MaxSpreadFraction);
        int nextBranch = 1;
        Vector2 previous = start;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 point = i == segments ? end
                : Vector2.Lerp(start, end, (i + random.NextSingle() * arc.SegmentJitterFraction - arc.SegmentJitterFraction / 2) / segments)
                    + normal * ((2 * random.NextSingle() - 1) * spread);
            DrawArcSegment(sprites, pixel, previous, point, arc, opacity);
            if (branchDepth > 0 && i < segments && i == nextBranch)
            {
                float side = random.NextSingle() < 0.5f ? -1 : 1;
                float reach = spread * (1 + random.NextSingle()) * branchDepth;
                Vector2 tip = point + span / length * reach * (arc.BranchMinForwardFraction + random.NextSingle())
                    + normal * (reach * side);
                DrawJaggedLine(sprites, pixel, point, tip, arc with { Width = arc.Width * arc.BranchWidthFraction },
                    random, opacity * arc.BranchOpacityFraction, branchDepth - 1);
                nextBranch += random.Next(arc.MinBranchGap, arc.MaxBranchGap + 1);
            }

            previous = point;
        }
    }

    /// <summary>Draws a glowing stroke using a pixel texture.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="pixel">A white pixel texture to draw lines with.</param>
    /// <param name="start">One end.</param>
    /// <param name="end">The other end.</param>
    /// <param name="arc">The colours and width.</param>
    /// <param name="opacity">How solid the stroke is, from 0 to 1.</param>
    private static void DrawArcSegment(SpriteBatch sprites, Texture2D pixel, Vector2 start, Vector2 end,
        ElectricArcStyle arc, float opacity)
    {
        Vector2 span = end - start;
        float length = span.Length();
        float angle = MathF.Atan2(span.Y, span.X);
        var origin = new Vector2(0, 0.5f);
        sprites.Draw(pixel, start, null, arc.GlowColor * (opacity * arc.OuterGlowOpacityFraction), angle, origin,
            new Vector2(length + 1, arc.Width * arc.OuterGlowWidths), SpriteEffects.None, 0);
        sprites.Draw(pixel, start, null, arc.GlowColor * (opacity * arc.InnerGlowOpacityFraction), angle, origin,
            new Vector2(length + 1, arc.Width * arc.InnerGlowWidths), SpriteEffects.None, 0);
        sprites.Draw(pixel, start, null, arc.CoreColor * opacity, angle, origin,
            new Vector2(length + 1, arc.Width), SpriteEffects.None, 0);
    }

    /// <summary>Draws an image centred on a point.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="file">The image's path inside AppData.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="width">The width to draw at.</param>
    /// <param name="degrees">The clockwise turn.</param>
    /// <param name="opacity">How solid it is, from 0 to 1.</param>
    private void Sprite(
        SpriteBatch sprites, string file, Vector2 centre, float width, float degrees, float opacity)
    {
        Texture2D image = texture(file);
        sprites.Draw(image, centre, null, Color.White * opacity, MathHelper.ToRadians(degrees),
            new Vector2(image.Width / 2f, image.Height / 2f), width / image.Width, SpriteEffects.None, 0);
    }
}
