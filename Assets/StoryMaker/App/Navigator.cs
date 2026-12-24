using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace StoryMaker
{
    /// <summary>Works out walking routes around whatever the author has built. Rebuilt when things move.</summary>
    public sealed class Navigator
    {
        readonly World world;
        readonly NavMeshBuildSettings settings;
        readonly NavMeshPath path = new NavMeshPath();
        readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        NavMeshData data; NavMeshDataInstance instance;
        AsyncOperation building;
        bool dirty; float wait;

        public Navigator(World world)
        {
            this.world = world;
            var s = NavMesh.CreateSettings();
            s.agentRadius = 0.3f; s.agentHeight = 1.7f; s.agentClimb = 0.38f; s.agentSlope = 48f; s.overrideVoxelSize = true; s.voxelSize = 0.1f; s.minRegionArea = 0.3f;
            settings = s;
            data = new NavMeshData(settings.agentTypeID);
            instance = NavMesh.AddNavMeshData(data);
            Physics.SyncTransforms();
            NavMeshBuilder.UpdateNavMeshData(data, settings, Collect(), Area());
        }

        public void Dispose()
        {
            if (building != null && !building.isDone) NavMeshBuilder.Cancel(data);
            instance.Remove(); Object.Destroy(data);
            NavMesh.RemoveSettings(settings.agentTypeID);
        }

        Bounds Area()
        {
            // Everything the author placed plus some ground around it, so a huge empty field costs nothing.
            var b = new Bounds(Vector3.zero, new Vector3(40, 10, 40));
            foreach (var v in world.All) if (v.data.shape == null || v.data.shape.solid) b.Encapsulate(v.t.position);
            if (world.around?.Land != null) { world.around.Land.land.Range(out var low, out var high); b.Encapsulate(new Vector3(0, low, 0)); b.Encapsulate(new Vector3(0, high, 0)); }
            b.Expand(new Vector3(40, 30, 40));
            b.size = Vector3.Min(b.size, new Vector3(400, 160, 400));
            return b;
        }

        List<NavMeshBuildSource> Collect()
        {
            sources.Clear();
            // Things on the move won't be where they are now for long.
            var left = new List<NavMeshBuildMarkup>();
            foreach (var v in world.All) if (PropMoves.Moving(v.data)) left.Add(new NavMeshBuildMarkup { root = v.t, ignoreFromBuild = true });
            NavMeshBuilder.CollectSources(Area(), Looks.SolidMask, NavMeshCollectGeometry.PhysicsColliders, 0, left, sources);
            return sources;
        }

        /// <summary>Call when something solid has moved, appeared or gone.</summary>
        public void Changed() => dirty = true;

        public void Tick(float dt)
        {
            wait -= dt;
            if (!dirty || wait > 0f || building != null && !building.isDone) return;
            dirty = false; wait = 0.6f;
            building = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, Collect(), Area());
        }

        /// <summary>Fills in the corners of a route. Without one, it's a straight line.</summary>
        public void Route(Vector3 from, Vector3 to, List<Vector3> corners)
        {
            corners.Clear();
            var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(from, out var a, 1.5f, filter) && NavMesh.SamplePosition(to, out var b, 3f, filter) && NavMesh.CalculatePath(a.position, b.position, filter, path) && path.status != NavMeshPathStatus.PathInvalid)
            {
                corners.AddRange(path.corners);
                if (corners.Count > 0) corners.RemoveAt(0);
                if (corners.Count > 0 && path.status == NavMeshPathStatus.PathComplete && Flat(corners[corners.Count - 1] - to) < 0.6f) corners[corners.Count - 1] = to;
            }
            if (corners.Count == 0) corners.Add(to);
        }

        public static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        public static bool Ground(Vector3 at, out float y, float above = 1.1f, float below = 3f)
        {
            y = at.y;
            if (!Physics.Raycast(at + Vector3.up * above, Vector3.down, out var hit, above + below, Looks.SolidMask, QueryTriggerInteraction.Ignore)) return false;
            y = hit.point.y;
            return true;
        }
    }
}
