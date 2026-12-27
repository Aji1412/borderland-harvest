using System;

namespace BorderlandHarvest
{
    /// <summary>
    /// Centralized decoupled Event Bus per GDD v2 Section 6.3.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int, GameCyclePhase> OnCycleChanged;
        public static event Action<int> OnPlotStateChanged;
        public static event Action<int, int> OnTrustUpdated;
        public static event Action<int, int> OnCoinsUpdated;
        public static event Action<DisasterSO> OnDisasterTriggered;
        public static event Action<bool> OnSoftPauseChanged;
        public static event Action<WorkerAI> OnWorkerUpdated;
        public static event Action<NotificationData> OnNotificationRequested;
        public static event Action<string> OnNotificationDismissed;
        public static event Action<string> OnAudioHook;
        public static event Action<string> OnCausalLogAdded;

        public static void RaiseCycleChanged(int cycle, GameCyclePhase phase) => OnCycleChanged?.Invoke(cycle, phase);
        public static void RaisePlotStateChanged(int plotIndex) => OnPlotStateChanged?.Invoke(plotIndex);
        public static void RaiseTrustUpdated(int newTrust, int delta) => OnTrustUpdated?.Invoke(newTrust, delta);
        public static void RaiseCoinsUpdated(int newCoins, int delta) => OnCoinsUpdated?.Invoke(newCoins, delta);
        public static void RaiseDisasterTriggered(DisasterSO disaster) => OnDisasterTriggered?.Invoke(disaster);
        public static void RaiseSoftPauseChanged(bool isPaused) => OnSoftPauseChanged?.Invoke(isPaused);
        public static void RaiseWorkerUpdated(WorkerAI worker) => OnWorkerUpdated?.Invoke(worker);
        public static void RaiseNotificationRequested(NotificationData data) => OnNotificationRequested?.Invoke(data);
        public static void RaiseNotificationDismissed(string id) => OnNotificationDismissed?.Invoke(id);
        public static void RaiseAudioHook(string sfxId) => OnAudioHook?.Invoke(sfxId);
        public static void RaiseCausalLogAdded(string entry) => OnCausalLogAdded?.Invoke(entry);

        public static void ClearAll()
        {
            OnCycleChanged = null;
            OnPlotStateChanged = null;
            OnTrustUpdated = null;
            OnCoinsUpdated = null;
            OnDisasterTriggered = null;
            OnSoftPauseChanged = null;
            OnWorkerUpdated = null;
            OnNotificationRequested = null;
            OnNotificationDismissed = null;
            OnAudioHook = null;
            OnCausalLogAdded = null;
        }
    }
}
