using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A point on the vehicle or pedestrian path graph. <see cref="Position"/> is a real world
    /// coordinate; <see cref="Heading"/> is in degrees, the same unit Sanny's
    /// <c>get_closest_car_node_with_heading</c> stores in the angle output.
    /// </summary>
    public readonly struct RoadNode : IEquatable<RoadNode>
    {
        private readonly bool _bound;

        public readonly CVector Position;
        public readonly float Heading;
        public readonly bool HasHeading;

        internal RoadNode(CVector position)
        {
            Position = position;
            Heading = 0f;
            HasHeading = false;
            _bound = true;
        }

        internal RoadNode(CVector position, float headingDegrees)
        {
            Position = position;
            Heading = headingDegrees;
            HasHeading = true;
            _bound = true;
        }

        /// <summary>True when the game returned a node.</summary>
        public bool IsValid
        {
            get { return _bound; }
        }

        public bool Equals(RoadNode other)
        {
            return _bound == other._bound && Position.X == other.Position.X &&
                Position.Y == other.Position.Y && Position.Z == other.Position.Z &&
                Heading == other.Heading && HasHeading == other.HasHeading;
        }

        public override bool Equals(object obj) => obj is RoadNode other && Equals(other);

        public override int GetHashCode()
        {
            return Position.X.GetHashCode() ^ Position.Y.GetHashCode() ^
                Position.Z.GetHashCode() ^ Heading.GetHashCode();
        }

        public static bool operator ==(RoadNode a, RoadNode b) => a.Equals(b);

        public static bool operator !=(RoadNode a, RoadNode b) => !a.Equals(b);

        public override string ToString()
        {
            if (!_bound)
                return "RoadNode(invalid)";

            return HasHeading
                ? "RoadNode(" + Position.X.ToString("0.0") + ", " + Position.Y.ToString("0.0") +
                    ", " + Position.Z.ToString("0.0") + "; " + Heading.ToString("0") + "°)"
                : "RoadNode(" + Position.X.ToString("0.0") + ", " + Position.Y.ToString("0.0") +
                    ", " + Position.Z.ToString("0.0") + ")";
        }
    }

    /// <summary>Two consecutive car-path nodes and the direction between them.</summary>
    public readonly struct StraightRoad
    {
        private readonly bool _bound;

        public readonly RoadNode Node1;
        public readonly RoadNode Node2;
        public readonly float Heading;

        internal StraightRoad(RoadNode node1, RoadNode node2, float headingDegrees)
        {
            Node1 = node1;
            Node2 = node2;
            Heading = headingDegrees;
            _bound = true;
        }

        public bool IsValid
        {
            get { return _bound; }
        }

        public override string ToString()
        {
            return _bound ? "StraightRoad(" + Node1 + " -> " + Node2 + ")" : "StraightRoad(invalid)";
        }
    }

    /// <summary>
    /// Pathfinding helpers (Sanny's <c>Path</c> class). They answer the questions a mission
    /// asks before spawning something: where is the nearest road, which way does it face, and
    /// how do I close this area to traffic?
    ///
    /// <code>
    /// RoadNode node = Roads.GetClosestCarNode(Player.Local.Position);
    /// Car car = Car.Create(Model.Taxi, node.Position, node.Heading);
    /// </code>
    /// </summary>
    public static partial class Roads
    {
        /// <summary>Enables all car paths inside the box defined by two opposite corners.</summary>
        public static void SwitchOn(CVector cornerA, CVector cornerB)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SWITCH_ROADS_ON,
                cornerA.X, cornerA.Y, cornerA.Z, cornerB.X, cornerB.Y, cornerB.Z);
        }

        /// <summary>Disables all car paths inside the box defined by two opposite corners.</summary>
        public static void SwitchOff(CVector cornerA, CVector cornerB)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SWITCH_ROADS_OFF,
                cornerA.X, cornerA.Y, cornerA.Z, cornerB.X, cornerB.Y, cornerB.Z);
        }

        /// <summary>Enables all pedestrian paths inside the box.</summary>
        public static void SwitchPedOn(CVector cornerA, CVector cornerB)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SWITCH_PED_ROADS_ON,
                cornerA.X, cornerA.Y, cornerA.Z, cornerB.X, cornerB.Y, cornerB.Z);
        }

        /// <summary>Disables all pedestrian paths inside the box.</summary>
        public static void SwitchPedOff(CVector cornerA, CVector cornerB)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SWITCH_PED_ROADS_OFF,
                cornerA.X, cornerA.Y, cornerA.Z, cornerB.X, cornerB.Y, cornerB.Z);
        }

        /// <summary>Nearest car-path node to a world position.</summary>
        public static RoadNode GetClosestCarNode(CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_CLOSEST_CAR_NODE,
                position.X, position.Y, position.Z,
                new LocalVar(0), new LocalVar(1), new LocalVar(2));

            return new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 0),
                ScriptCall.FloatAt(locals, 1),
                ScriptCall.FloatAt(locals, 2)));
        }

        /// <summary>Nearest pedestrian-path node to a world position.</summary>
        public static RoadNode GetClosestPedNode(CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_CLOSEST_CHAR_NODE,
                position.X, position.Y, position.Z,
                new LocalVar(0), new LocalVar(1), new LocalVar(2));

            return new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 0),
                ScriptCall.FloatAt(locals, 1),
                ScriptCall.FloatAt(locals, 2)));
        }

        /// <summary>
        /// Nearest car-path node plus the heading a car should use to sit on the road
        /// (<c>GET_CLOSEST_CAR_NODE_WITH_HEADING</c>). The angle is in degrees.
        /// </summary>
        public static RoadNode GetClosestCarNodeWithHeading(CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_CLOSEST_CAR_NODE_WITH_HEADING,
                position.X, position.Y, position.Z,
                new LocalVar(0), new LocalVar(1), new LocalVar(2), new LocalVar(3));

            return new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 0),
                ScriptCall.FloatAt(locals, 1),
                ScriptCall.FloatAt(locals, 2)),
                ScriptCall.FloatAt(locals, 3));
        }

        /// <summary>Gets the nth car-path node closest to a position (1 is the nearest).</summary>
        public static RoadNode GetNthClosestCarNode(CVector position, int n)
        {
            if (n < 1)
                throw new GameplayException("Roads.GetNthClosestCarNode: n empieza en 1.");

            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_NTH_CLOSEST_CAR_NODE,
                position.X, position.Y, position.Z, n,
                new LocalVar(0), new LocalVar(1), new LocalVar(2));

            return new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 0),
                ScriptCall.FloatAt(locals, 1),
                ScriptCall.FloatAt(locals, 2)));
        }

        /// <summary>
        /// Two car-path nodes that form a straight stretch near <paramref name="position"/>.
        /// Useful to spawn traffic that is already aligned with the road.
        /// </summary>
        public static StraightRoad GetClosestStraightRoad(CVector position, float minDistance = 0f,
            float maxDistance = 9999f)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_CLOSEST_STRAIGHT_ROAD,
                position.X, position.Y, position.Z, minDistance, maxDistance,
                new LocalVar(0), new LocalVar(1), new LocalVar(2),
                new LocalVar(3), new LocalVar(4), new LocalVar(5), new LocalVar(6));

            RoadNode node1 = new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 0),
                ScriptCall.FloatAt(locals, 1),
                ScriptCall.FloatAt(locals, 2)));
            RoadNode node2 = new RoadNode(new CVector(
                ScriptCall.FloatAt(locals, 3),
                ScriptCall.FloatAt(locals, 4),
                ScriptCall.FloatAt(locals, 5)));
            return new StraightRoad(node1, node2, ScriptCall.FloatAt(locals, 6));
        }
    }
}
