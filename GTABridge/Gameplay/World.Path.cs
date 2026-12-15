using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    public static partial class World
    {
        private static void ValidatePathRequest(CVector start, CVector target, int maxNodes,
            float distLimit, int forcedTargetNode, string operation)
        {
            ValidateFinite(start, operation, "start");
            ValidateFinite(target, operation, "target");
            if (maxNodes <= 0 || maxNodes > 64)
                throw new GameplayException(operation + ": maxNodes " + maxNodes + " is out of range.\n" +
                    "        Pass a value between 1 and 64 (8 is the game's usual route buffer).");
            if (float.IsNaN(distLimit) || float.IsInfinity(distLimit) || distLimit <= 0f)
                throw new GameplayException(operation + ": distLimit " + distLimit + " must be a finite positive number.");
            if (forcedTargetNode < -1 || forcedTargetNode >= CPathFind.NodeCount)
                throw new GameplayException(operation + ": forcedTargetNode " + forcedTargetNode +
                    " is out of range.\n        Pass -1 to let the game choose the closest node.");
        }

        /// <summary>
        /// Pedestrian or car route query over <c>CPathFind::DoPathSearch</c> (0x439070).
        /// Returns the route nodes in order (empty when no route exists). Validates the game
        /// thread, finite endpoints, maxNodes 1..64, distLimit &gt; 0 and the forced node range.
        /// </summary>
        public static CPathNode[] FindPath(CVector start, CVector target, bool pedestrian = true,
            int maxNodes = 8, int forcedTargetNode = -1, float distLimit = CPathFind.DefaultDistanceLimit)
        {
            const string Operation = "World.FindPath";
            GameplayRuntime.EnsureGameThread();
            ValidatePathRequest(start, target, maxNodes, distLimit, forcedTargetNode, Operation);
            float distance;
            return CPathFind.ThePaths.DoPathSearch(
                pedestrian ? CPathFind.PathTypePed : CPathFind.PathTypeCar,
                start, -1, target, (short)maxNodes, null, out distance, distLimit, forcedTargetNode);
        }

        /// <summary>Car route query over <c>CPathFind::DoPathSearch</c> with the vehicle bound to the search.</summary>
        public static CPathNode[] FindPath(CVector start, CVector target, Car car,
            int maxNodes = 8, int forcedTargetNode = -1, float distLimit = CPathFind.DefaultDistanceLimit)
        {
            const string Operation = "World.FindPath";
            GameplayRuntime.EnsureGameThread();
            if (!car.Exists)
                throw GameplayException.Stale("car", Operation);
            ValidatePathRequest(start, target, maxNodes, distLimit, forcedTargetNode, Operation);
            float distance;
            return CPathFind.ThePaths.DoPathSearch(CPathFind.PathTypeCar, start, -1, target,
                (short)maxNodes, car.Raw, out distance, distLimit, forcedTargetNode);
        }
    }
}
