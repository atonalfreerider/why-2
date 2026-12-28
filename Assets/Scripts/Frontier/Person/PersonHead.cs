using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Somebody who stands there: a head, three and a half times as large as a real one (<see cref="Why.Head"/>). Its place is the middle of
    /// the mind, the zero of their river; everything that holds on to somebody asks for a place of the head.
    /// </summary>
    public sealed class PersonHead
    {
        /// <summary>How many times a real head, for a grown person.</summary>
        public const float Larger = 3.4f;

        /// <summary>The radius the light of what stays was measured against (PersonLaw.Pool): it keeps its share of the mind.</summary>
        const float Stone = 0.080f;

        /// <summary>The widest the gold in the middle of the mind gets, in units of the mind.</summary>
        const float GoldHeart = 0.5f;

        public readonly Head Head;

        /// <summary>The middle of the mind, metres of the stage.</summary>
        public Vector3 Place;

        /// <summary>Degrees turned to the right of the way the one looks (+z).</summary>
        public float Yaw;

        /// <summary>As large as the one (1), or smaller.</summary>
        public float Size = 1;

        /// <summary>How bright; how much is there; the radius of the light of what stays and of the gold in its middle, and how much it shines.</summary>
        public float Light = 1, Here = 1, Pool, Gold, Inner = 1;

        /// <summary>0 awake, 1 asleep.</summary>
        public float Asleep;

        public bool Shown;

        public PersonHead(Transform stage, string shape, string name, int queue = 2950)
        {
            Head = new Head(stage, shape, PeoplesData.Blue, queue, name);
        }

        /// <summary>The metres of the stage a metre of this head measures.</summary>
        public float Scale => Larger * Size;

        public HeadShape Shape => Head.Shape;

        /// <summary>A place of the shape (metres of a real head) on the stage.</summary>
        public Vector3 Of(Vector3 local) => Place + Quaternion.Euler(0, Yaw, 0) * ((local - Shape.MindAt) * Scale);

        public Vector3 Top => Of(Shape.Crown);
        public Vector3 Brow => Of(Shape.Brow);
        public Vector3 Nape => Of(Shape.Nape);
        public Vector3 Chin => Of(Shape.Chin);
        public Vector3 Neck => Of(Shape.Neck);

        /// <summary>The middle between the eyes.</summary>
        public Vector3 Eyes => Of(new Vector3(0, Shape.EyeL.y, Shape.EyeL.z));

        /// <summary>Where they look, on the stage.</summary>
        public Vector3 Forward => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;

        /// <summary>A shard of the mind: where its middle is on the stage, and light in it.</summary>
        public Vector3 Shard(int i) => PersonRoot.Stage.InverseTransformPoint(Head.Shard(i));

        public void Glow(int shard, Color tier, float much) => Head.Light(shard, tier, much);

        /// <summary>Once a frame: it stands where it was put, and what has changed goes to it.</summary>
        public void Write()
        {
            float show = PersonRoot.Show.x;
            bool on = Shown && Here > 0.002f && Light * show > 0.002f;
            Head.Shown = on;
            if (!on) return;
            Quaternion turn = Quaternion.Euler(0, Yaw, 0);
            Head.Place(Place - turn * (Shape.MindAt * Scale), turn, Scale);
            Head.Alpha = Here;
            Head.Bright = Light * Mathf.Lerp(1, 0.42f, Asleep) * show;
            Head.MindBright = Light * Mathf.Lerp(1, 0.7f + 0.3f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.25f), Asleep) * show;
            Head.Awake = 1 - Asleep;
            // gold is a heart in the mind, however much there is: the mind round it stays blue
            Head.Keep(Mathf.Min(1.3f, Pool / Stone), Mathf.Min(GoldHeart, Gold / Stone), Inner);
            Head.Tick();
        }
    }
}
