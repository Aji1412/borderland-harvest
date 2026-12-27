using System;
using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    [Serializable]
    public class WaypointNode
    {
        public string nodeId;
        public Transform point;
        public List<string> neighborIds = new List<string>();
    }

    /// <summary>
    /// Dynamic Waypoint Graph supporting runtime relocation of Plots & Houses
    /// and runtime registration of newly built Plots & Houses by Human Builders.
    /// </summary>
    public class WaypointGraph : MonoBehaviour
    {
        public List<WaypointNode> nodes = new List<WaypointNode>();

        private readonly Dictionary<string, WaypointNode> _lookup = new Dictionary<string, WaypointNode>();

        private void Awake()
        {
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            _lookup.Clear();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && !string.IsNullOrEmpty(nodes[i].nodeId))
                    _lookup[nodes[i].nodeId] = nodes[i];
            }
        }

        public void AddOrUpdateNode(string nodeId, Vector3 worldPos, params string[] neighbors)
        {
            if (_lookup.Count == 0) RebuildLookup();
            if (_lookup.TryGetValue(nodeId, out var existing))
            {
                if (existing.point != null) existing.point.position = worldPos;
                return;
            }

            var ptObj = new GameObject($"WP_{nodeId}");
            ptObj.transform.SetParent(transform, false);
            ptObj.transform.position = worldPos;

            var node = new WaypointNode
            {
                nodeId = nodeId,
                point = ptObj.transform,
                neighborIds = new List<string>(neighbors)
            };
            nodes.Add(node);
            _lookup[nodeId] = node;

            // Make links bidirectional with Hub / listed neighbors
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (_lookup.TryGetValue(neighbors[i], out var nb))
                {
                    if (!nb.neighborIds.Contains(nodeId))
                        nb.neighborIds.Add(nodeId);
                }
            }
        }

        public void UpdateNodePosition(string nodeId, Vector3 worldPos)
        {
            if (_lookup.Count == 0) RebuildLookup();
            if (_lookup.TryGetValue(nodeId, out var existing) && existing.point != null)
            {
                existing.point.position = worldPos;
            }
            else
            {
                AddOrUpdateNode(nodeId, worldPos, "Hub");
            }
        }

        public Vector3 GetPosition(string nodeId)
        {
            if (_lookup.Count == 0) RebuildLookup();
            if (_lookup.TryGetValue(nodeId, out var n) && n.point != null)
                return n.point.position;
            return Vector3.zero;
        }

        public string FindNearestNodeId(Vector3 worldPos)
        {
            if (_lookup.Count == 0) RebuildLookup();
            string bestId = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || n.point == null) continue;
                float d = (n.point.position - worldPos).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestId = n.nodeId;
                }
            }
            return bestId;
        }

        public List<Vector3> GetPathPositions(string fromId, string toId)
        {
            if (_lookup.Count == 0) RebuildLookup();
            var result = new List<Vector3>();
            if (string.IsNullOrEmpty(fromId) || string.IsNullOrEmpty(toId)) return result;
            if (!_lookup.ContainsKey(fromId) || !_lookup.ContainsKey(toId)) return result;
            if (fromId == toId)
            {
                result.Add(_lookup[toId].point.position);
                return result;
            }

            var queue = new Queue<string>();
            var cameFrom = new Dictionary<string, string>();
            queue.Enqueue(fromId);
            cameFrom[fromId] = null;

            bool found = false;
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                if (cur == toId) { found = true; break; }

                var neighbors = _lookup[cur].neighborIds;
                for (int i = 0; i < neighbors.Count; i++)
                {
                    string next = neighbors[i];
                    if (!cameFrom.ContainsKey(next) && _lookup.ContainsKey(next))
                    {
                        cameFrom[next] = cur;
                        queue.Enqueue(next);
                    }
                }
            }

            if (!found)
            {
                result.Add(_lookup[toId].point.position);
                return result;
            }

            string step = toId;
            while (step != null)
            {
                result.Add(_lookup[step].point.position);
                step = cameFrom[step];
            }
            result.Reverse();
            return result;
        }

        public float EstimateDistance(string fromId, string toId)
        {
            return Vector3.Distance(GetPosition(fromId), GetPosition(toId));
        }

        private void OnDrawGizmos()
        {
            if (nodes == null) return;
            Gizmos.color = new Color(0.95f, 0.78f, 0.25f, 0.85f);
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || n.point == null) continue;
                Gizmos.DrawSphere(n.point.position + Vector3.up * 0.12f, 0.14f);
                if (n.neighborIds == null) continue;
                for (int j = 0; j < n.neighborIds.Count; j++)
                {
                    var target = nodes.Find(x => x.nodeId == n.neighborIds[j]);
                    if (target != null && target.point != null)
                        Gizmos.DrawLine(n.point.position + Vector3.up * 0.12f, target.point.position + Vector3.up * 0.12f);
                }
            }
        }
    }
}
