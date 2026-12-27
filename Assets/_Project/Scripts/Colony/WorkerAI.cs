using System.Collections.Generic;
using BorderlandHarvest.DOTS;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Autonomous Colony Worker (v0.8):
    /// - Procedural Idle, Walk, Watering (with watering can & splash), Harvesting & Sleeping animations
    /// - Random colony-yard Wandering when idle with no open tasks
    /// - Night Sleep phase returning to nearest ColonyHouse + Early Riser wake-up variable (04:30 vs 06:00)
    /// - DOTS parallel Mood + Hunger + Inter-Colony Relationships
    /// </summary>
    public class WorkerAI : MonoBehaviour
    {
        public const float BaseMoveSpeed = 3.8f;
        public const float BaseWorkDuration = 2.5f;
        public const float BaseWaterRestore = 50f;
        public const float BaseEnergyDrainPerSec = 2.5f;
        public const float BaseEnergyRecoverPerSec = 15f;

        [Header("Profile & Visuals")]
        public WorkerSO profile;
        public SpriteRenderer spriteRenderer;
        public BillboardSprite billboard;
        public WorkerAnimationController animController;
        public SpriteRenderer moodAlertIcon;
        public EmoticonBubbleController emoticonBubble;

        [Header("Runtime Stats")]
        public float energy = 100f;
        public float mood = 70f;
        public float hunger = 85f;
        public bool isBackgroundRevealed = false;
        public bool moodWarned = false;
        public int zeroMoodGraceCycles = 0;

        [Header("Player Task Priorities (1=High, 3=Low)")]
        [Range(1, 3)] public int waterPriority = 1;
        [Range(1, 3)] public int harvestPriority = 2;
        [Range(1, 3)] public int plantPriority = 3;

        public string WorkerId => profile != null ? profile.workerId : name;
        public string WorkerName => profile != null ? profile.workerName : name;
        public int CycleWage => EconomyCaps.ClampWage(profile != null ? profile.cycleWage : 8);
        public bool IsEarlyRiser => profile != null && profile.isEarlyRiser;
        public float WakeUpProgress => profile != null ? profile.wakeUpProgress : 0.95f;
        public bool IsAsleep { get; private set; }
        public bool WokeUpEarlyToday { get; private set; }
        public string CurrentNodeId { get; private set; } = "RestArea_0";
        public string StateLabel { get; private set; } = "Siap";
        public EmotionType CurrentEmotion => emoticonBubble != null ? emoticonBubble.CurrentDisplayedEmotion : ComputePassiveEmotion();

        private StateMachine<WorkerAI> _fsm;
        private IdleState _idleState;
        private WanderingState _wanderingState;
        private MovingState _movingState;
        private WorkingState _workingState;
        private RestingState _restingState;
        private NightSleepState _nightSleepState;

        private WaypointGraph _graph;
        private TaskDispatcher _dispatcher;
        private ColonyTask _activeTask;
        private List<Vector3> _currentPath = new List<Vector3>();
        private int _pathIdx;
        private bool _movingToRest;
        private bool _movingToNightSleep;
        private string _targetRestNodeId = "RestArea_0";
        private Vector3 _wanderTarget;
        private float _earlyMorningBoostTimer;
        private bool _tiredNotifSent;
        private bool _hungryNotifSent;

        public EmotionType ComputePassiveEmotion()
        {
            if (IsAsleep) return EmotionType.Tired;
            if (mood < 15f) return EmotionType.Angry;
            if (hunger < 30f) return EmotionType.Hungry;
            if (mood < 35f) return EmotionType.Sad;
            if (energy < 20f || StateLabel == "Istirahat" || StateLabel == "Ke Rumah") return EmotionType.Tired;
            if (energy < 42f) return EmotionType.Sweat;
            if (mood >= 82f) return EmotionType.Happy;
            if (mood >= 55f) return EmotionType.Neutral;
            return EmotionType.Sweat;
        }

        public void TriggerEmoticonBurst(EmotionType emo, float duration = 2.6f)
        {
            emoticonBubble?.ShowBurst(emo, duration);
        }

        public void RefreshPassiveEmoticon()
        {
            emoticonBubble?.SetPassiveEmotion(ComputePassiveEmotion());
        }

        public void Initialize(WorkerSO data, WaypointGraph graph, TaskDispatcher dispatcher, string startNode)
        {
            profile = data;
            _graph = graph;
            _dispatcher = dispatcher;
            CurrentNodeId = startNode;
            energy = 100f;
            mood = 70f;
            hunger = 85f;
            isBackgroundRevealed = false;
            moodWarned = false;
            zeroMoodGraceCycles = 0;
            IsAsleep = false;
            WokeUpEarlyToday = false;

            if (spriteRenderer != null && data != null && data.sprite != null)
                spriteRenderer.sprite = data.sprite;

            if (_graph != null)
                transform.position = _graph.GetPosition(startNode);

            // Disable BillboardSprite's duplicate walk bob when WorkerAnimationController is present
            if (animController != null && billboard != null)
                billboard.enableWalkBob = false;

            _fsm = new StateMachine<WorkerAI>(this);
            _idleState = new IdleState(this);
            _wanderingState = new WanderingState(this);
            _movingState = new MovingState(this);
            _workingState = new WorkingState(this);
            _restingState = new RestingState(this);
            _nightSleepState = new NightSleepState(this);
            _fsm.ChangeState(_idleState);
            RefreshPassiveEmoticon();
        }

        public int GetPriorityForTask(TaskType type)
        {
            switch (type)
            {
                case TaskType.TASK_WATER: return waterPriority;
                case TaskType.TASK_HARVEST: return harvestPriority;
                case TaskType.TASK_PLANT: return plantPriority;
                default: return 3;
            }
        }

        public void CycleWaterPriority()
        {
            waterPriority = (waterPriority % 3) + 1;
            GameEvents.RaiseWorkerUpdated(this);
        }

        public void CycleHarvestPriority()
        {
            harvestPriority = (harvestPriority % 3) + 1;
            GameEvents.RaiseWorkerUpdated(this);
        }

        public void FeedMeal(float restoreAmount = 45f)
        {
            hunger = Mathf.Clamp(hunger + restoreAmount, 0f, 100f);
            if (hunger >= 40f && _hungryNotifSent)
            {
                _hungryNotifSent = false;
                GameEvents.RaiseNotificationDismissed($"HUNGRY_{WorkerId}");
            }
            TriggerEmoticonBurst(EmotionType.Happy, 2.2f);
            RefreshPassiveEmoticon();
        }

        public void AdjustMood(float delta)
        {
            mood = Mathf.Clamp(mood + delta, 0f, 100f);
            if (mood < 25f && !moodWarned)
            {
                moodWarned = true;
                GameEvents.RaiseNotificationRequested(new NotificationData
                {
                    id = $"MOOD_{WorkerId}",
                    priority = NotificationPriority.WorkerTired,
                    title = $"Mood Kritis: {WorkerName}!",
                    hasTimer = false
                });
            }
            else if (mood >= 35f && moodWarned)
            {
                moodWarned = false;
                GameEvents.RaiseNotificationDismissed($"MOOD_{WorkerId}");
            }

            if (moodAlertIcon != null)
                moodAlertIcon.enabled = mood < 25f;

            RefreshPassiveEmoticon();
            GameEvents.RaiseWorkerUpdated(this);
        }

        public void BeginNightSleep()
        {
            _activeTask = null;
            _movingToRest = false;
            _movingToNightSleep = true;
            IsAsleep = false;
            WokeUpEarlyToday = false;
            _targetRestNodeId = GameManager.Instance != null
                ? GameManager.Instance.GetNearestHouseWaypoint(transform.position)
                : "RestArea_0";
            CurrentNodeId = _graph != null ? (_graph.FindNearestNodeId(transform.position) ?? CurrentNodeId) : CurrentNodeId;
            _currentPath = _graph != null ? _graph.GetPathPositions(CurrentNodeId, _targetRestNodeId) : new List<Vector3>();
            _pathIdx = 0;
            _fsm?.ChangeState(_movingState);
        }

        public void TickNightSleep(float dt, float nightProgress01)
        {
            if (_fsm == null) return;

            // Check if this worker wakes up (Early Risers wake at ~0.55 = 04:30!)
            if (IsAsleep && nightProgress01 >= WakeUpProgress)
            {
                IsAsleep = false;
                if (IsEarlyRiser)
                {
                    WokeUpEarlyToday = true;
                    _earlyMorningBoostTimer = 25f;
                    TriggerEmoticonBurst(EmotionType.Sparkle, 3.2f);
                    GameEvents.RaiseCausalLogAdded($"{WorkerName} bangun lebih pagi ({profile.wakeUpHourLabel}) dan siap merawat kebun!");
                }
                else
                {
                    TriggerEmoticonBurst(EmotionType.Happy, 2.0f);
                }
                _fsm.ChangeState(_idleState);
            }

            _fsm.Tick(dt);
            RefreshPassiveEmoticon();
        }

        public void WakeUpForMorning()
        {
            IsAsleep = false;
            _movingToNightSleep = false;
            _movingToRest = false;
            _activeTask = null;
            energy = Mathf.Max(energy, 95f);
            _tiredNotifSent = false;
            GameEvents.RaiseNotificationDismissed($"TIRED_{WorkerId}");
            _fsm?.ChangeState(_idleState);
            RefreshPassiveEmoticon();
        }

        public void ResetForNewSimDay()
        {
            IsAsleep = false;
            _movingToNightSleep = false;
            _activeTask = null;
            _movingToRest = false;
            _tiredNotifSent = false;
            _fsm?.ChangeState(_idleState);
            RefreshPassiveEmoticon();
        }

        public WorkerDotsMoodState ExportMoodToDots()
        {
            return new WorkerDotsMoodState
            {
                traitId = profile != null ? (byte)profile.trait : (byte)0,
                backgroundId = profile != null ? (byte)profile.hiddenBackground : (byte)0,
                hunger = hunger
            };
        }

        public void ApplyDotsTick(float moodDelta, float hungerDelta, bool needsFood, bool isStarving)
        {
            hunger = Mathf.Clamp(hunger + hungerDelta, 0f, 100f);

            if (needsFood && GameManager.Instance != null && GameManager.Instance.TryConsumeFoodPortion(1))
            {
                FeedMeal(45f);
            }
            else if (isStarving && !_hungryNotifSent)
            {
                _hungryNotifSent = true;
                TriggerEmoticonBurst(EmotionType.Hungry, 2.6f);
                GameEvents.RaiseNotificationRequested(new NotificationData
                {
                    id = $"HUNGRY_{WorkerId}",
                    priority = NotificationPriority.WorkerTired,
                    title = $"Koloni Lapar: {WorkerName}! Stok Pangan Habis!",
                    hasTimer = false
                });
            }

            if (Mathf.Abs(moodDelta) > 0.0001f)
                AdjustMood(moodDelta);
            else
                RefreshPassiveEmoticon();
        }

        /// <summary>
        /// Ticks worker FSM (used during both PrepSplice for lively idle/wandering and ColonySim for full work!).
        /// </summary>
        public void TickWorkerFSM(float dt)
        {
            if (_fsm == null) return;
            if (_earlyMorningBoostTimer > 0f) _earlyMorningBoostTimer = Mathf.Max(0f, _earlyMorningBoostTimer - dt);
            _fsm.Tick(dt);
            RefreshPassiveEmoticon();
        }

        public bool CheckEndOfCycleResign()
        {
            if (mood <= 0.1f)
            {
                zeroMoodGraceCycles++;
                if (zeroMoodGraceCycles >= 2) return true;
                GameEvents.RaiseCausalLogAdded($"{WorkerName} di ambang mengundurkan diri (Mood 0)! Bayar gaji & isi stok makanan.");
            }
            else
            {
                zeroMoodGraceCycles = 0;
            }
            return false;
        }

        private float GetEffectiveMoveSpeed()
        {
            float mult = profile != null ? profile.baseSpeedMultiplier : 1f;
            if (profile != null)
            {
                if (profile.trait == WorkerTrait.Swift) mult *= 1.25f;
                if (profile.trait == WorkerTrait.Steady) mult *= 0.85f;
            }
            if (hunger < 25f) mult *= 0.72f;
            if (_earlyMorningBoostTimer > 0f) mult *= 1.15f; // Early Riser morning vigor!
            return BaseMoveSpeed * mult;
        }

        private float GetEffectiveWorkDuration(TaskType taskType)
        {
            float dur = BaseWorkDuration;
            if (profile != null)
            {
                if (profile.trait == WorkerTrait.Cheery) dur *= 1.20f;
                if (profile.hiddenBackground == WorkerBackground.Desert && taskType == TaskType.TASK_WATER)
                    dur = Mathf.Max(0.8f, dur - 0.5f);
                if (profile.hiddenBackground == WorkerBackground.Baker && taskType == TaskType.TASK_HARVEST &&
                    GameManager.Instance != null && GameManager.Instance.CurrentDisaster != null && GameManager.Instance.CurrentDisaster.disasterId == "DIS_NORMAL")
                    dur *= 0.80f;
                if (profile.hiddenBackground == WorkerBackground.Peddler &&
                    GameManager.Instance != null && GameManager.Instance.VillageTrust < 40)
                    dur *= 0.85f;
            }
            if (_earlyMorningBoostTimer > 0f) dur *= 0.85f;
            return dur;
        }

        private float GetEnergyDrainRate()
        {
            float drain = BaseEnergyDrainPerSec;
            if (profile != null)
            {
                if (profile.trait == WorkerTrait.Swift) drain *= 1.25f;
                if (profile.trait == WorkerTrait.Thrifty) drain *= 0.75f;
            }
            if (hunger < 25f) drain *= 1.35f;
            return drain;
        }

        private float GetEnergyRecoverRate()
        {
            float rec = BaseEnergyRecoverPerSec;
            if (profile != null && profile.trait == WorkerTrait.Thrifty) rec *= 0.80f;
            return rec;
        }

        private void BeginMoveTo(string targetNode, bool toRest)
        {
            _movingToRest = toRest;
            _movingToNightSleep = false;
            if (toRest) _targetRestNodeId = targetNode;
            CurrentNodeId = _graph != null ? (_graph.FindNearestNodeId(transform.position) ?? CurrentNodeId) : CurrentNodeId;
            _currentPath = _graph != null ? _graph.GetPathPositions(CurrentNodeId, targetNode) : new List<Vector3>();
            _pathIdx = 0;
            _fsm.ChangeState(_movingState);
        }

        private Vector3 PickRandomWanderPoint()
        {
            var gm = GameManager.Instance;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector3 cand = new Vector3(Random.Range(-7.2f, 7.6f), 0f, Random.Range(-6.2f, 5.8f));
                bool clear = true;
                if (gm != null)
                {
                    if (gm.stoneWell != null && Vector3.Distance(cand, gm.stoneWell.transform.position) < 2.2f) clear = false;
                    if (gm.hybridLabBuilding != null && Vector3.Distance(cand, gm.hybridLabBuilding.transform.position) < 2.4f) clear = false;
                }
                if (clear) return cand;
            }
            return new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-1f, 1f));
        }

        private bool TryClaimOpenTaskIfAllowed()
        {
            var gm = GameManager.Instance;
            if (gm == null) return false;
            // Allow tasks during ColonySim OR early-riser dawn tending during NightSleep!
            bool allowWork = gm.CurrentPhase == GameCyclePhase.ColonySim ||
                             (gm.CurrentPhase == GameCyclePhase.NightSleep && WokeUpEarlyToday);
            if (!allowWork || _dispatcher == null) return false;

            if (energy < 20f)
            {
                if (!_tiredNotifSent)
                {
                    _tiredNotifSent = true;
                    GameEvents.RaiseNotificationRequested(new NotificationData
                    {
                        id = $"TIRED_{WorkerId}",
                        priority = NotificationPriority.WorkerTired,
                        title = $"Pekerja Lelah: {WorkerName}",
                        hasTimer = false
                    });
                }
                BeginMoveTo(gm.GetNearestHouseWaypoint(transform.position), true);
                return true;
            }

            var task = _dispatcher.ClaimBestTask(this, _graph);
            if (task != null)
            {
                _activeTask = task;
                BeginMoveTo(task.targetNodeId, false);
                return true;
            }
            return false;
        }

        // ======================================================================
        // WORKER FSM STATES (Idle, Random Wander, Moving, Working, Resting, NightSleep)
        // ======================================================================
        private class IdleState : IState
        {
            private readonly WorkerAI _w;
            private float _idleTimer;
            private float _nextWanderDelay;

            public IdleState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _w.StateLabel = _w.WokeUpEarlyToday && GameManager.Instance != null && GameManager.Instance.CurrentPhase == GameCyclePhase.NightSleep
                    ? "Bangun Pagi!"
                    : "Santai";
                _w.animController?.SetAnimState(WorkerAnimState.Idle);
                if (_w.billboard != null) _w.billboard.isMoving = false;
                _idleTimer = 0f;
                _nextWanderDelay = Random.Range(2.0f, 4.2f);
            }

            public void Tick(float dt)
            {
                if (_w.TryClaimOpenTaskIfAllowed()) return;

                _idleTimer += dt;
                if (_idleTimer >= _nextWanderDelay)
                {
                    _w._wanderTarget = _w.PickRandomWanderPoint();
                    _w._fsm.ChangeState(_w._wanderingState);
                }
            }

            public void Exit() { }
        }

        private class WanderingState : IState
        {
            private readonly WorkerAI _w;
            private float _timeout;

            public WanderingState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _w.StateLabel = "Jalan-jalan";
                _w.animController?.SetAnimState(WorkerAnimState.Walk);
                if (_w.billboard != null) _w.billboard.isMoving = true;
                _timeout = 5.5f;
            }

            public void Tick(float dt)
            {
                // Immediately interrupt strolling if a work task opens!
                if (_w.TryClaimOpenTaskIfAllowed()) return;

                _timeout -= dt;
                Vector3 pos = _w.transform.position;
                Vector3 to = _w._wanderTarget - pos;
                to.y = 0f;

                if (_w.spriteRenderer != null && Mathf.Abs(to.x) > 0.05f)
                    _w.spriteRenderer.flipX = to.x < 0f;

                float strollSpeed = _w.GetEffectiveMoveSpeed() * 0.58f;
                if (to.magnitude <= strollSpeed * dt + 0.12f || _timeout <= 0f)
                {
                    _w._fsm.ChangeState(_w._idleState);
                }
                else
                {
                    _w.transform.position = pos + to.normalized * (strollSpeed * dt);
                }
            }

            public void Exit()
            {
                if (_w.billboard != null) _w.billboard.isMoving = false;
            }
        }

        private class MovingState : IState
        {
            private readonly WorkerAI _w;
            public MovingState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _w.StateLabel = (_w._movingToRest || _w._movingToNightSleep) ? "Ke Rumah" : "Berjalan";
                _w.animController?.SetAnimState(WorkerAnimState.Walk);
                if (_w.billboard != null) _w.billboard.isMoving = true;
            }

            public void Tick(float dt)
            {
                if (_w._currentPath == null || _w._pathIdx >= _w._currentPath.Count)
                {
                    Arrive();
                    return;
                }

                Vector3 target = _w._currentPath[_w._pathIdx];
                Vector3 pos = _w.transform.position;
                Vector3 to = target - pos;
                to.y = 0f;

                if (_w.spriteRenderer != null && Mathf.Abs(to.x) > 0.05f)
                    _w.spriteRenderer.flipX = to.x < 0f;

                float step = _w.GetEffectiveMoveSpeed() * (_w._movingToNightSleep ? 1.35f : 1.0f) * dt;
                if (to.magnitude <= step + 0.08f)
                {
                    _w.transform.position = new Vector3(target.x, pos.y, target.z);
                    _w._pathIdx++;
                    if (_w._pathIdx >= _w._currentPath.Count) Arrive();
                }
                else
                {
                    _w.transform.position = pos + to.normalized * step;
                }
            }

            private void Arrive()
            {
                if (_w._movingToNightSleep)
                {
                    _w._movingToNightSleep = false;
                    _w.CurrentNodeId = _w._targetRestNodeId;
                    _w._fsm.ChangeState(_w._nightSleepState);
                }
                else if (_w._movingToRest)
                {
                    _w.CurrentNodeId = _w._targetRestNodeId;
                    _w._fsm.ChangeState(_w._restingState);
                }
                else if (_w._activeTask != null)
                {
                    _w.CurrentNodeId = _w._activeTask.targetNodeId;
                    _w._fsm.ChangeState(_w._workingState);
                }
                else
                {
                    _w._fsm.ChangeState(_w._idleState);
                }
            }

            public void Exit()
            {
                if (_w.billboard != null) _w.billboard.isMoving = false;
            }
        }

        private class WorkingState : IState
        {
            private readonly WorkerAI _w;
            private float _timer;
            private float _duration;
            public WorkingState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _timer = 0f;
                TaskType tt = _w._activeTask != null ? _w._activeTask.type : TaskType.TASK_WATER;
                _duration = _w.GetEffectiveWorkDuration(tt);
                _w.StateLabel = tt == TaskType.TASK_HARVEST ? "Memanen" : "Menyiram";
                _w.animController?.SetAnimState(tt == TaskType.TASK_HARVEST ? WorkerAnimState.Harvesting : WorkerAnimState.Watering);

                // Face toward the plot center while watering/harvesting!
                var gm = GameManager.Instance;
                if (gm != null && _w._activeTask != null && _w._activeTask.plotIndex >= 0 && _w._activeTask.plotIndex < gm.plots.Count)
                {
                    float dx = gm.plots[_w._activeTask.plotIndex].transform.position.x - _w.transform.position.x;
                    if (_w.spriteRenderer != null && Mathf.Abs(dx) > 0.05f)
                        _w.spriteRenderer.flipX = dx < 0f;
                }
            }

            public void Tick(float dt)
            {
                if (_w._activeTask == null)
                {
                    _w._fsm.ChangeState(_w._idleState);
                    return;
                }

                _timer += dt;
                _w.energy = Mathf.Max(0f, _w.energy - _w.GetEnergyDrainRate() * dt);
                if (_w.energy < 20f) _w.AdjustMood(-1.5f * dt);

                if (_timer >= _duration)
                {
                    bool isGardener = _w.profile != null && _w.profile.hiddenBackground == WorkerBackground.Gardener;
                    var gm = GameManager.Instance;
                    if (gm != null && _w._activeTask.plotIndex >= 0 && _w._activeTask.plotIndex < gm.plots.Count)
                    {
                        var plot = gm.plots[_w._activeTask.plotIndex];
                        if (_w._activeTask.type == TaskType.TASK_WATER)
                        {
                            float power = BaseWaterRestore * (_w.profile != null && _w.profile.trait == WorkerTrait.Steady ? 1.25f : 1f);
                            plot.ApplyWater(power, isGardener);
                        }
                        else if (_w._activeTask.type == TaskType.TASK_HARVEST)
                        {
                            var crop = plot.Harvest(isGardener);
                            if (crop != null) gm.AddHarvestedCrop(crop);
                        }
                    }

                    _w._dispatcher?.CompleteTask(_w._activeTask);
                    _w._activeTask = null;
                    GameEvents.RaiseWorkerUpdated(_w);
                    _w._fsm.ChangeState(_w._idleState);
                }
            }

            public void Exit()
            {
                _w.animController?.SetAnimState(WorkerAnimState.Idle);
            }
        }

        private class RestingState : IState
        {
            private readonly WorkerAI _w;
            public RestingState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _w.StateLabel = "Istirahat";
                _w.animController?.SetAnimState(WorkerAnimState.Sleeping);
                if (_w.billboard != null) _w.billboard.isMoving = false;
            }

            public void Tick(float dt)
            {
                _w.energy = Mathf.Min(100f, _w.energy + _w.GetEnergyRecoverRate() * dt);
                if (_w.energy >= 80f)
                {
                    _w.AdjustMood(1.5f * dt);
                    _w._tiredNotifSent = false;
                    GameEvents.RaiseNotificationDismissed($"TIRED_{_w.WorkerId}");
                    _w._fsm.ChangeState(_w._idleState);
                }
                GameEvents.RaiseWorkerUpdated(_w);
            }

            public void Exit() { }
        }

        private class NightSleepState : IState
        {
            private readonly WorkerAI _w;
            public NightSleepState(WorkerAI w) => _w = w;

            public void Enter()
            {
                _w.IsAsleep = true;
                _w.StateLabel = "Tidur (Zzz)";
                _w.animController?.SetAnimState(WorkerAnimState.Sleeping);
                if (_w.billboard != null) _w.billboard.isMoving = false;
                _w.RefreshPassiveEmoticon();
            }

            public void Tick(float dt)
            {
                _w.energy = Mathf.Min(100f, _w.energy + 12f * dt);
                _w.mood = Mathf.Min(100f, _w.mood + 1.0f * dt);
            }

            public void Exit()
            {
                _w.IsAsleep = false;
                _w.animController?.SetAnimState(WorkerAnimState.Idle);
            }
        }
    }
}
