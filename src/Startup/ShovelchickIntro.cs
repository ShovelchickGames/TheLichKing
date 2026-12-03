// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ShovelchickGames.Startup;

/// <summary>Plays the Shovelchick Games studio ident once.</summary>
internal sealed class ShovelchickIntro : IDisposable
{
    /// <summary>When the walk ends, in seconds.</summary>
    private float WalkEnd => _settings.Timeline.WalkEnd;
    /// <summary>When the turn ends, in seconds.</summary>
    private float TurnEnd => _settings.Timeline.TurnEnd;
    /// <summary>When the shovel is fully raised, in seconds.</summary>
    private float LiftEnd => _settings.Timeline.LiftEnd;
    /// <summary>When the shovel strikes the ground, in seconds.</summary>
    private float Impact => _settings.Timeline.Impact;
    /// <summary>How long the figure takes to recover from the strike, in seconds.</summary>
    private float Recovery => _settings.Timeline.Recovery;
    /// <summary>When the ident ends, in seconds.</summary>
    private float End => _settings.Timeline.End;
    /// <summary>The height of the ground on the canvas.</summary>
    private float Ground => _settings.Ground;
    /// <summary>The horizontal position where the figure comes to rest.</summary>
    private float Center => _settings.Center;
    /// <summary>The canvas width.</summary>
    private int Width => _settings.CanvasWidth;
    /// <summary>The canvas height.</summary>
    private int Height => _settings.CanvasHeight;
    /// <summary>The silhouette's colour.</summary>
    private Color Ink => _settings.InkColor;

    private readonly ShovelchickIntroSettings _settings;
    private readonly GraphicsDevice _device;
    private readonly Texture2D _wordmark;
    private readonly RenderTarget2D _frame;
    private readonly SpriteBatch _sprites;
    private readonly BasicEffect _effect;
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[2400];
    private int _vertexCount;
    private float _time;

    /// <summary>Creates the drawing resources for the ident.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="wordmark">The studio name, owned by the caller.</param>
    /// <param name="settings">What the ident shows and when.</param>
    public ShovelchickIntro(GraphicsDevice device, Texture2D wordmark, ShovelchickIntroSettings settings)
    {
        _settings = settings;
        _device = device;
        _wordmark = wordmark;
        _frame = new RenderTarget2D(device, Width, Height, false, SurfaceFormat.Color,
            DepthFormat.None, 4, RenderTargetUsage.DiscardContents);
        _sprites = new SpriteBatch(device);
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            Projection = Matrix.CreateOrthographicOffCenter(0, Width, Height, 0, 0, 1),
        };
    }

    /// <summary>Time until the figure comes to rest. The rest of the intro holds that frame.</summary>
    public TimeSpan AnimationDuration => TimeSpan.FromSeconds(Impact + Recovery);

    /// <summary>True once the ident has reached its end.</summary>
    public bool IsComplete => _time >= End;

    /// <summary>Moves the ident forward, stopping at its end.</summary>
    /// <param name="elapsed">Time since the previous call.</param>
    public void Advance(TimeSpan elapsed) => _time = Math.Min(End, _time + (float)elapsed.TotalSeconds);

    /// <summary>Jumps to the end of the ident.</summary>
    public void Skip() => _time = End;

    /// <summary>Draws the current frame, scaled to fit the viewport.</summary>
    public void Draw()
    {
        Viewport original = _device.Viewport;
        float scale = Math.Min(original.Width / (float)Width, original.Height / (float)Height);
        int width = (int)(Width * scale);
        int height = (int)(Height * scale);
        if (width == 0 || height == 0)
            return;

        RenderTargetBinding[] previousTargets = _device.GetRenderTargets();
        _device.SetRenderTarget(_frame);
        try
        {
            _device.Clear(_settings.BackgroundColor);
            DrawScene();
            if (_time >= Impact)
            {
                _sprites.Begin();
                _sprites.Draw(_wordmark, new Vector2(Center, Ground + _settings.WordmarkOffset), null, Color.White, 0,
                    new Vector2(_wordmark.Width / 2f, 0), 1, SpriteEffects.None, 0);
                _sprites.End();
            }
        }
        finally
        {
            _device.SetRenderTargets(previousTargets);
            _device.Viewport = original;
        }

        _device.Clear(_settings.BackgroundColor);
        Rectangle destination = new((original.Width - width) / 2, (original.Height - height) / 2, width, height);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _sprites.Draw(_frame, destination, Color.White);
        _sprites.End();
    }

    /// <summary>Builds and draws the figure onto the canvas.</summary>
    private void DrawScene()
    {
        _vertexCount = 0;
        DrawPerformer();
        _device.RasterizerState = RasterizerState.CullNone;
        _device.DepthStencilState = DepthStencilState.None;
        _device.BlendState = BlendState.Opaque;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _vertexCount / 3);
        }
    }

    /// <summary>Adds the walking, turning and striking figure and the shovel for the current time.</summary>
    private void DrawPerformer()
    {
        const float start = -66;
        float strideLength = (Center - start) / 8;
        const float brakingTime = .45f;
        float braking = Progress(WalkEnd - brakingTime, WalkEnd);
        float distance = Progress(0, WalkEnd) + brakingTime / WalkEnd * braking * braking * (1 - braking);
        float steps = 8 * distance;
        float turn = Ease(WalkEnd, TurnEnd);
        float settle = Ease(WalkEnd - .32f, WalkEnd);
        float lift = Ease(TurnEnd, LiftEnd);
        float strike = MathF.Pow(Progress(LiftEnd, Impact), 2.1f);
        float recover = Ease(Impact, Impact + Recovery);
        float brace = strike * (1 - recover);
        float x = start + steps * strideLength;
        float cadence = steps * MathF.PI;
        float moving = 1 - settle;
        float bounce = (1 - MathF.Cos(2 * cadence - .45f)) * 2.6f * moving;
        float pelvis = MathF.Sin(cadence - .35f) * 3.5f * moving;
        float sway = MathF.Sin(cadence - 1.1f) * 3 * moving;
        Vector2 body = new(x + pelvis - 17 * lift + 8 * brace, Ground - 16 - bounce + 17 * brace - 4 * lift);
        Vector2 At(float horizontal, float vertical) => body + new Vector2(horizontal, vertical);

        (Vector2 Sole, float Pitch, float ToePivot) Foot(float offset, float walkStance, float frontStance, float liftShift)
        {
            float cycle = steps * .5f + offset;
            float landing = MathF.Floor(cycle);
            float phase = cycle - landing;
            const float toeOff = .59f;
            float swing = MathHelper.Clamp((phase - toeOff) / (1 - toeOff), 0, 1);

            float Contact(float step) => step >= 7
                ? Center + walkStance
                : start + (step + .60f) * strideLength;

            // Keep the support foot planted. The last swing lands directly in the shorter stopping stance.
            float landingStep = 2 * (landing - offset);
            float travel = swing + .18f * swing * (1 - swing);
            float soleX = MathHelper.SmoothStep(Contact(landingStep), Contact(landingStep + 2), travel);
            // Lift quickly after toe-off, then lower the heel along a single smooth arc.
            float liftPhase = swing + .28f * swing * (1 - swing);
            float liftArc = MathF.Sin(MathF.PI * liftPhase);
            float clearance = 18 * liftArc * liftArc;
            float heelRoll = MathHelper.SmoothStep(-.26f, 0, phase / .14f);
            const float rollStart = .43f;
            float toeRoll = MathHelper.SmoothStep(0, .43f, (phase - rollStart) / (toeOff - rollStart));
            float pitch = phase < toeOff
                ? heelRoll + toeRoll
                : MathHelper.SmoothStep(.43f, -.26f, swing);

            soleX += (frontStance - walkStance) * turn + liftShift * lift;
            // Move the roll from toe to heel only in midair. During stance the contact stays fixed.
            float toePivot = phase < toeOff
                ? (phase < rollStart ? 0 : 1)
                : MathHelper.SmoothStep(1, 0, (swing - .20f) / .60f);
            return (new Vector2(soleX, Ground - clearance), pitch * moving, toePivot);
        }

        float hipRock = 2 * moving * MathF.Sin(cadence);
        float hipStride = 4 * moving * MathF.Cos(cadence - .28f);
        float hipHeight = -129 + 4 * moving;
        DrawLeg(At(-6 - 7 * turn - hipStride, hipHeight + hipRock),
            Foot(.5f, -16, -24, -9), turn, brace, -1);
        DrawLeg(At(5 + 8 * turn + hipStride, hipHeight - hipRock),
            Foot(0, 16, 17, -6), turn, brace, 1);

        const float gripDistance = 128;
        float carryTilt = MathHelper.Lerp(.68f, .74f, turn) + MathF.Sin(2 * cadence - .6f) * .025f * moving;
        float tilt = MathHelper.Lerp(carryTilt, 2.88f, lift);
        tilt = MathHelper.Lerp(tilt, .13f, strike);
        Vector2 axis = new(MathF.Sin(tilt), -MathF.Cos(tilt));
        Vector2 normal = new(-axis.Y, axis.X);
        Vector2 dragTip = new(MathHelper.Lerp(x - 107, Center - 69, turn), Ground);
        Vector2 carry = dragTip + new Vector2(MathF.Sin(carryTilt), -MathF.Cos(carryTilt)) * gripDistance;
        Vector2 raised = new(Center + 26, Ground - 232);
        Vector2 plantedGrip = new Vector2(Center, Ground) + axis * gripDistance;
        Vector2 lowerHand = Vector2.Lerp(Vector2.Lerp(carry, raised, lift), plantedGrip, strike);
        Vector2 tip = lowerHand - axis * gripDistance;

        Vector2 leftShoulder = At(14 + 10 * turn, -194);
        Vector2 leftHand = At(20 + 8 * turn, -112 + 11 * lift);
        Vector2 leftElbow = At(19 + 25 * turn, -150 + 7 * lift);
        if (turn > 0)
        {
            // Start the far arm inside the torso and reveal it as the shoulder turns into view.
            Vector2 seam = At(9, -154);
            DrawArm(leftShoulder, Vector2.Lerp(seam, leftElbow, turn), Vector2.Lerp(seam, leftHand, turn));
        }

        DrawOutline(body, turn, sway + 7 * brace, cadence, moving);

        Segment(tip + axis * 25, tip + axis * 170, 5, Ink);
        Vector2 socket = tip + axis * 38;
        Vector2 lip = tip + axis * 9;
        Quad(socket - normal * 10, socket + normal * 10, lip + normal * 14, lip - normal * 14, Ink);
        Triangle(lip - normal * 14, lip + normal * 14, tip, Ink);
        Vector2 shoulder = At(-14 - 8 * turn + sway, -194);
        Vector2 elbow = Bend(shoulder, lowerHand, 52, 48, -1);
        Vector2 forwardElbow = Vector2.Lerp(shoulder, lowerHand, .42f) + new Vector2(-32, 12);
        DrawArm(shoulder, Vector2.Lerp(elbow, forwardElbow, turn), lowerHand);
    }

    /// <summary>Adds the body, head and hair.</summary>
    /// <param name="body">The point the body hangs from.</param>
    /// <param name="turn">How far the figure has turned to the front, from 0 to 1.</param>
    /// <param name="sway">The sideways lean of the upper body.</param>
    /// <param name="cadence">The position in the walking cycle, in radians.</param>
    /// <param name="moving">How much the figure is still moving, from 0 to 1.</param>
    private void DrawOutline(Vector2 body, float turn, float sway, float cadence, float moving)
    {
        Vector2 previousLeft = default;
        Vector2 previousRight = default;
        for (int row = 0; row < _settings.Outline.Length; row++)
        {
            ShovelchickOutlinePoint sample = _settings.Outline[row];
            float crown = MathHelper.Clamp((47 - sample.Y) / 44, 0, 1);
            float y = -271 + sample.Y * .90f + 7 * crown * turn;
            float lean = sway * MathHelper.Clamp((-y - 122) / 140, 0, 1);
            float frontWidth = sample.FrontWidth * (1 - .26f * crown);
            float left = MathHelper.Lerp((sample.Left - 98) * .87f, -frontWidth, turn);
            float right = MathHelper.Lerp((sample.Right - 98) * .87f, frontWidth, turn);
            // The ends of the swept hair follow the head a fraction of a step later.
            float hairWeight = MathHelper.Clamp((sample.Y - 12) / 27, 0, 1)
                * MathHelper.Clamp((72 - sample.Y) / 13, 0, 1) * moving;
            float lag = 1.3f + sample.Y * .036f;
            float flutter = MathF.Sin(2 * cadence - lag);
            Vector2 a = body + new Vector2(left + lean + hairWeight * (5.3f * flutter - 2.2f),
                y + hairWeight * MathF.Cos(2 * cadence - lag) * 3.8f);
            Vector2 b = body + new Vector2(right + lean, y);
            if (row > 0)
                Quad(previousLeft, previousRight, b, a, Ink);

            previousLeft = a;
            previousRight = b;
        }
    }

    /// <summary>Adds one leg and its foot.</summary>
    /// <param name="hip">The top of the leg.</param>
    /// <param name="foot">The position and tilt of the foot.</param>
    /// <param name="turn">How far the figure has turned to the front, from 0 to 1.</param>
    /// <param name="brace">How far the figure is braced from the strike, from 0 to 1.</param>
    /// <param name="outward">Which way the toes point in the front stance, -1 or 1.</param>
    private void DrawLeg(Vector2 hip, (Vector2 Sole, float Pitch, float ToePivot) foot, float turn, float brace, float outward)
    {
        float heel = MathHelper.Lerp(-6, -8, turn);
        float toe = MathHelper.Lerp(20, 8, turn);
        float pivot = MathHelper.Lerp(heel, toe, foot.ToePivot);
        float cosine = MathF.Cos(foot.Pitch);
        float sine = MathF.Sin(foot.Pitch);
        Vector2 FootPoint(float x, float y) => foot.Sole + new Vector2(
            pivot + (x - pivot) * cosine - y * sine, (x - pivot) * sine + y * cosine);
        Vector2 ankle = FootPoint(0, -8);
        Vector2 knee = Bend(hip, ankle, 74, 71, -1);
        knee.X = MathHelper.Lerp(knee.X, (hip.X + ankle.X) * .5f + 4 * brace, turn);

        Vector2 thigh = Vector2.Normalize(knee - hip);
        Vector2 shin = Vector2.Normalize(ankle - knee);
        Vector2 kneeDirection = Vector2.Normalize(thigh + shin);

        (Vector2 Back, Vector2 Front) Section(Vector2 center, Vector2 direction, float back, float front)
        {
            Vector2 forward = new(direction.Y, -direction.X);
            return (center - forward * back, center + forward * front);
        }

        void Join((Vector2 Back, Vector2 Front) top, (Vector2 Back, Vector2 Front) bottom)
            => Quad(top.Back, top.Front, bottom.Front, bottom.Back, Ink);

        // Share the knee edge so the thigh and calf form one contour as the leg bends.
        var hipEdge = Section(hip, thigh, 14, 12);
        var thighEdge = Section(Vector2.Lerp(hip, knee, .30f), thigh, 12.5f, 11.5f);
        var kneeEdge = Section(knee, kneeDirection, 6, 7.5f);
        var calfEdge = Section(Vector2.Lerp(knee, ankle, .29f), shin, MathHelper.Lerp(10, 8.5f, turn), 6.5f);
        var lowerShinEdge = Section(Vector2.Lerp(knee, ankle, .71f), shin, 6.3f, 5);
        Vector2 footDown = new(-sine, cosine);
        Vector2 ankleDirection = Vector2.Normalize(shin + footDown);
        var ankleEdge = Section(ankle, ankleDirection, 3.8f, 4);
        Ellipse(hip, 14, 15, Ink, 24);
        ReadOnlySpan<(Vector2 Back, Vector2 Front)> sections =
            [hipEdge, thighEdge, kneeEdge, calfEdge, lowerShinEdge, ankleEdge];
        var previousSection = sections[0];
        for (int row = 1; row < sections.Length - 1; row++)
        {
            var above = sections[row - 1];
            var corner = sections[row];
            var below = sections[row + 1];
            for (int sample = 0; sample <= 5; sample++)
            {
                float t = sample / 5f;
                var nextSection = (RoundCorner(above.Back, corner.Back, below.Back, t),
                    RoundCorner(above.Front, corner.Front, below.Front, t));
                Join(previousSection, nextSection);
                previousSection = nextSection;
            }
        }
        Join(previousSection, ankleEdge);

        // The forefoot fans out below the ankle in the front view, with each foot angled outward.
        Vector2 Contour(float sideX, float sideY, float frontX, float frontY, float spread = 0)
            => FootPoint(MathHelper.Lerp(sideX, frontX + outward * spread, turn),
                MathHelper.Lerp(sideY, frontY, turn));

        Vector2 footCenter = FootPoint(0, -4);
        ReadOnlySpan<Vector2> footOutline =
        [
            Contour(heel, 0, -7, 0, 3),
            Contour(-7.5f, -2.5f, -9, -2.5f, 3),
            Contour(-7, -6.5f, -7, -5.5f, 2),
            // Carry the heel and instep back into the shin so the ankle has one continuous edge.
            ankleEdge.Back - shin * 5,
            ankleEdge.Front - shin * 5,
            Contour(9, -7, 6, -7, 1),
            Contour(16, -5.5f, 8.5f, -5.5f, 2),
            Contour(21, -4.5f, 9.5f, -3.5f, 3),
            Contour(22, -2.5f, 9, -1.5f, 3),
            Contour(toe, 0, 7.5f, 0, 3),
        ];
        Vector2 previousPoint = footOutline[0];
        for (int i = 1; i < footOutline.Length - 1; i++)
        {
            for (int sample = 0; sample <= 4; sample++)
            {
                Vector2 nextPoint = RoundCorner(footOutline[i - 1], footOutline[i], footOutline[i + 1], sample / 4f);
                Triangle(footCenter, previousPoint, nextPoint, Ink);
                previousPoint = nextPoint;
            }
        }
        // Keep the sole straight between the heel and toe contacts.
        Triangle(footCenter, previousPoint, footOutline[^1], Ink);
        Triangle(footCenter, footOutline[^1], footOutline[0], Ink);
    }

    /// <summary>Rounds a contour through the midpoints on either side of a corner.</summary>
    private static Vector2 RoundCorner(Vector2 before, Vector2 corner, Vector2 after, float t)
    {
        Vector2 entry = Vector2.Lerp(before, corner, .5f);
        Vector2 exit = Vector2.Lerp(corner, after, .5f);
        return Vector2.Lerp(Vector2.Lerp(entry, corner, t), Vector2.Lerp(corner, exit, t), t);
    }

    /// <summary>Adds one arm.</summary>
    /// <param name="shoulder">The top of the arm.</param>
    /// <param name="elbow">The elbow.</param>
    /// <param name="hand">The hand.</param>
    private void DrawArm(Vector2 shoulder, Vector2 elbow, Vector2 hand)
    {
        Taper(shoulder, elbow, 7.8f, 4.9f, Ink);
        Taper(elbow, hand, 5.2f, 3, Ink);
        Ellipse(shoulder, 8, 8, Ink, 20);
        Ellipse(elbow, 5, 5, Ink, 16);
        Ellipse(hand, 4.5f, 6, Ink, 16);
    }

    /// <summary>Finds the middle joint of a two-part limb.</summary>
    /// <param name="start">The first end of the limb.</param>
    /// <param name="end">The other end.</param>
    /// <param name="upper">The length from the first end to the joint.</param>
    /// <param name="lower">The length from the joint to the other end.</param>
    /// <param name="side">1 or -1, choosing which way the joint bends.</param>
    /// <returns>The joint's position.</returns>
    private static Vector2 Bend(Vector2 start, Vector2 end, float upper, float lower, float side)
    {
        Vector2 offset = end - start;
        float distance = Math.Max(offset.Length(), .001f);
        Vector2 direction = offset / distance;
        float along = MathHelper.Clamp((upper * upper - lower * lower + distance * distance) / (2 * distance), 0, upper);
        float outward = MathF.Sqrt(upper * upper - along * along);
        return start + direction * along + new Vector2(-direction.Y, direction.X) * outward * side;
    }

    /// <summary>Measures how far the current time is through an interval.</summary>
    /// <param name="start">The interval's start, in seconds.</param>
    /// <param name="end">The interval's end, in seconds.</param>
    /// <returns>A value from 0 to 1.</returns>
    private float Progress(float start, float end) => MathHelper.Clamp((_time - start) / (end - start), 0, 1);

    /// <summary>As <see cref="Progress"/>, with a smooth start and finish.</summary>
    /// <param name="start">The interval's start, in seconds.</param>
    /// <param name="end">The interval's end, in seconds.</param>
    /// <returns>A value from 0 to 1.</returns>
    private float Ease(float start, float end) => MathHelper.SmoothStep(0, 1, Progress(start, end));
    /// <summary>Adds a straight line of even width.</summary>
    /// <param name="a">One end.</param>
    /// <param name="b">The other end.</param>
    /// <param name="width">The line's width.</param>
    /// <param name="color">The line's colour.</param>
    private void Segment(Vector2 a, Vector2 b, float width, Color color) => Taper(a, b, width / 2, width / 2, color);

    /// <summary>Adds a line whose width changes along its length.</summary>
    /// <param name="a">One end.</param>
    /// <param name="b">The other end.</param>
    /// <param name="start">Half the width at the first end.</param>
    /// <param name="end">Half the width at the other end.</param>
    /// <param name="color">The line's colour.</param>
    private void Taper(Vector2 a, Vector2 b, float start, float end, Color color)
    {
        Vector2 delta = b - a;
        if (delta.LengthSquared() < .001f)
            return;

        Vector2 normal = Vector2.Normalize(new Vector2(-delta.Y, delta.X));
        Quad(a - normal * start, a + normal * start, b + normal * end, b - normal * end, color);
    }

    /// <summary>Adds a filled ellipse.</summary>
    /// <param name="center">The middle.</param>
    /// <param name="x">The horizontal radius.</param>
    /// <param name="y">The vertical radius.</param>
    /// <param name="color">The fill colour.</param>
    /// <param name="sides">The number of triangles it is made from.</param>
    private void Ellipse(Vector2 center, float x, float y, Color color, int sides = 32)
    {
        Vector2 last = center + new Vector2(x, 0);
        for (int step = 1; step <= sides; step++)
        {
            float angle = step * MathHelper.TwoPi / sides;
            Vector2 next = center + new Vector2(MathF.Cos(angle) * x, MathF.Sin(angle) * y);
            Triangle(center, last, next, color);
            last = next;
        }
    }

    /// <summary>Adds a filled four-sided shape, with corners given in order.</summary>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="d">The fourth corner.</param>
    /// <param name="color">The fill colour.</param>
    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }

    /// <summary>Adds a triangle of one colour.</summary>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="color">The fill colour.</param>
    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) => Triangle(a, b, c, color, color, color);

    /// <summary>Adds a triangle with a colour at each corner.</summary>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="first">The colour at the first corner.</param>
    /// <param name="second">The colour at the second corner.</param>
    /// <param name="third">The colour at the third corner.</param>
    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color first, Color second, Color third)
    {
        _vertices[_vertexCount++] = new VertexPositionColor(new Vector3(a, 0), first);
        _vertices[_vertexCount++] = new VertexPositionColor(new Vector3(b, 0), second);
        _vertices[_vertexCount++] = new VertexPositionColor(new Vector3(c, 0), third);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _effect.Dispose();
        _frame.Dispose();
        _sprites.Dispose();
    }
}
