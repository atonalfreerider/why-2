using System.Collections.Generic;
using UnityEngine;

namespace Why.Humans.Lives
{
    /// <summary>
    /// What a famous person did, in one word and in one small shape of points: the shape stands at the start of the name, the
    /// same wherever the person appears. The thirteen roles of figures.json share nine shapes.
    /// </summary>
    public static class Roles
    {
        /// <summary>The points of a shape, each within the unit circle (x to the right, y up).</summary>
        static readonly Vector2[]
            Crown = { P(-1, 0.55f), P(-0.5f, -0.5f), P(0, 0.75f), P(0.5f, -0.5f), P(1, 0.55f) },
            Chevron = { P(0, 0.85f), P(-0.5f, 0.2f), P(0.5f, 0.2f), P(-1, -0.45f), P(1, -0.45f) },
            Halo = { P(0, 0), P(0, 1), P(0.87f, 0.5f), P(0.87f, -0.5f), P(0, -1), P(-0.87f, -0.5f), P(-0.87f, 0.5f) },
            Thought = { P(-1, -0.35f), P(-0.2f, -0.1f), P(0.8f, 0.25f) },
            Pyramid = { P(0, 0.9f), P(-0.5f, 0), P(0.5f, 0), P(-1, -0.9f), P(0, -0.9f), P(1, -0.9f) },
            Block = { P(-0.72f, 0.72f), P(0.72f, 0.72f), P(-0.72f, -0.72f), P(0.72f, -0.72f) },
            Wave = { P(-1, -0.2f), P(-0.5f, 0.55f), P(0, 0), P(0.5f, -0.55f), P(1, 0.2f) },
            Fork = { P(0, -1), P(0, -0.3f), P(-0.45f, 0.3f), P(0.45f, 0.3f), P(-0.9f, 0.9f), P(0.9f, 0.9f) },
            Needle = { P(0, 1.05f), P(-0.5f, 0), P(0.5f, 0), P(0, -1.05f) };

        static Vector2 P(float x, float y) => new Vector2(x, y);

        /// <summary>The shape of a role from figures.json, or null for a role without one.</summary>
        public static Vector2[] Shape(string role)
        {
            switch (role)
            {
                case "ruler": return Crown;
                case "military": return Chevron;
                case "religious": return Halo;
                case "philosopher":
                case "economist": return Thought;
                case "scientist": return Pyramid;
                case "inventor": return Block;
                case "writer":
                case "artist":
                case "entertainer":
                case "athlete": return Wave;
                case "reformer": return Fork;
                case "explorer": return Needle;
                default: return null;
            }
        }

        /// <summary>Size of the i-th point of a role's shape (1 = the usual): a thought grows from point to point.</summary>
        public static float PointSize(string role, int i) => Shape(role) == Thought ? 0.7f + 0.45f * i : 1f;

        /// <summary>Heads of a state or a government without a crown: figures.json files them under ruler, but they led.</summary>
        static readonly HashSet<string> Uncrowned = new HashSet<string>
        {
            "pericles", "george_washington", "thomas_jefferson", "abraham_lincoln", "bismarck", "lenin", "winston_churchill",
            "joseph_stalin", "ataturk", "franklin_d_roosevelt", "jawaharlal_nehru", "adolf_hitler", "charles_de_gaulle",
            "francisco_franco", "mao_zedong", "deng_xiaoping", "ronald_reagan", "indira_gandhi", "john_f_kennedy",
            "mikhail_gorbachev", "donald_trump", "vladimir_putin", "angela_merkel", "barack_obama"
        };

        /// <summary>The role in one word, as it stands after the name.</summary>
        public static string Word(string role, string id)
        {
            switch (role)
            {
                case "ruler": return Uncrowned.Contains(id) ? "leader" : role;
                case "military": return "commander";
                case "religious": return "faith";
                default: return role ?? "";
            }
        }
    }
}
