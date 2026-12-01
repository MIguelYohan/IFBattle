using System.Collections.Generic;

namespace IFBattle.EditorTools
{
    /// <summary>
    /// Ancoras medidas pixel a pixel em cada frame dos sprite sheets.
    /// LocalX: deslocamento horizontal para os pes ficarem no pivô.
    /// FootY: deslocamento vertical para o ponto mais baixo do corpo tocar o chão.
    /// </summary>
    public static class FighterSpriteMetrics
    {
        public readonly struct Anchor
        {
            public readonly float LocalX;
            public readonly float FootY;

            public Anchor(float localX, float footY)
            {
                LocalX = localX;
                FootY = footY;
            }
        }

        public static readonly Dictionary<string, Anchor> Player1 = new Dictionary<string, Anchor>
        {
            { "idle",     new Anchor(+0.302f, 1.190f) },
            { "idle2",    new Anchor(+0.371f, 0.850f) },
            { "walk",     new Anchor(-0.009f, 1.150f) },
            { "walk2",    new Anchor(-0.073f, 1.145f) },
            { "punch",    new Anchor(+0.403f, 1.125f) },
            { "punch2",   new Anchor(+0.251f, 1.015f) },
            { "kick",     new Anchor(-0.290f, 1.030f) },
            { "kick2",    new Anchor(-0.235f, 1.055f) },
            { "block",    new Anchor(+0.052f, 1.145f) },
            { "hurt",     new Anchor(+0.529f, 1.065f) },
            { "dash",     new Anchor(+0.059f, 0.995f) },
            { "crouch",   new Anchor(-0.068f, 1.120f) },
            { "victory",  new Anchor(+0.058f, 1.120f) },
            { "knockout", new Anchor(-0.266f, 1.120f) },
        };

        public static readonly Dictionary<string, Anchor> Player2 = new Dictionary<string, Anchor>
        {
            { "idle",     new Anchor(+0.313f, 0.835f) },
            { "idle2",    new Anchor(+0.296f, 0.665f) },
            { "walk",     new Anchor(-0.149f, 0.990f) },
            { "walk2",    new Anchor(-0.153f, 1.020f) },
            { "punch",    new Anchor(+0.074f, 0.770f) },
            { "punch2",   new Anchor(+0.189f, 0.765f) },
            { "kick",     new Anchor(-0.212f, 0.805f) },
            { "kick2",    new Anchor(-0.015f, 0.800f) },
            { "block",    new Anchor(+0.010f, 0.905f) },
            { "hurt",     new Anchor(+0.345f, 0.920f) },
            { "dash",     new Anchor(+0.244f, 0.865f) },
            { "crouch",   new Anchor(+0.020f, 0.965f) },
            { "victory",  new Anchor(+0.154f, 0.900f) },
            { "knockout", new Anchor(+0.080f, 0.985f) },
        };
    }
}
