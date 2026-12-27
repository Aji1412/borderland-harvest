using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    public enum TaskType
    {
        TASK_WATER,
        TASK_PLANT,
        TASK_HARVEST,
        TASK_REPAIR
    }

    public class ColonyTask
    {
        public string taskId;
        public TaskType type;
        public int plotIndex;
        public string targetNodeId;
        public float urgency; // 0..100 (higher = more urgent)
        public string claimedByWorkerId;
        public bool isCompleted;
    }

    /// <summary>
    /// Atomic Priority Task Dispatcher:
    /// Player Priority (1 highest .. 3 lowest) -> Urgency desc -> Waypoint distance asc.
    /// </summary>
    public class TaskDispatcher : MonoBehaviour
    {
        private readonly List<ColonyTask> _tasks = new List<ColonyTask>(16);

        public void ClearAllTasks()
        {
            _tasks.Clear();
        }

        public void PostOrUpdateTask(TaskType type, int plotIndex, string nodeId, float urgency)
        {
            string id = $"{type}_{plotIndex}";
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].taskId == id && !_tasks[i].isCompleted)
                {
                    _tasks[i].urgency = urgency;
                    return;
                }
            }

            _tasks.Add(new ColonyTask
            {
                taskId = id,
                type = type,
                plotIndex = plotIndex,
                targetNodeId = nodeId,
                urgency = urgency,
                claimedByWorkerId = null,
                isCompleted = false
            });
        }

        public void CancelTask(TaskType type, int plotIndex)
        {
            string id = $"{type}_{plotIndex}";
            for (int i = _tasks.Count - 1; i >= 0; i--)
            {
                if (_tasks[i].taskId == id)
                    _tasks.RemoveAt(i);
            }
        }

        public void ReleaseWorkerClaims(string workerId)
        {
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].claimedByWorkerId == workerId && !_tasks[i].isCompleted)
                    _tasks[i].claimedByWorkerId = null;
            }
        }

        public void CompleteTask(ColonyTask task)
        {
            if (task == null) return;
            task.isCompleted = true;
            _tasks.Remove(task);
        }

        public ColonyTask ClaimBestTask(WorkerAI worker, WaypointGraph graph)
        {
            ColonyTask best = null;
            int bestPrio = int.MaxValue;
            float bestUrgency = -1f;
            float bestDist = float.MaxValue;

            string workerNode = worker.CurrentNodeId;

            for (int i = 0; i < _tasks.Count; i++)
            {
                var t = _tasks[i];
                if (t.isCompleted || !string.IsNullOrEmpty(t.claimedByWorkerId)) continue;

                int prio = worker.GetPriorityForTask(t.type);
                float dist = graph != null ? graph.EstimateDistance(workerNode, t.targetNodeId) : 0f;

                bool isBetter = false;
                if (prio < bestPrio) isBetter = true;
                else if (prio == bestPrio && t.urgency > bestUrgency + 0.1f) isBetter = true;
                else if (prio == bestPrio && Mathf.Abs(t.urgency - bestUrgency) <= 0.1f && dist < bestDist) isBetter = true;

                if (isBetter)
                {
                    best = t;
                    bestPrio = prio;
                    bestUrgency = t.urgency;
                    bestDist = dist;
                }
            }

            if (best != null)
            {
                best.claimedByWorkerId = worker.WorkerId;
            }
            return best;
        }
    }
}
