using System;
using System.Threading.Tasks;

namespace DoomScroller.UI
{
    public enum ConnectionLostState { Hidden, Lost, Connecting }

    // Plain C# state for the connection-lost overlay. Lost -> (Retry) Connecting ->
    // Hidden on success, or back to Lost when the retry fails again.
    public sealed class ConnectionLostModel
    {
        private readonly Func<Task> _retry;
        private readonly Func<bool> _isLoaded;

        public ConnectionLostState State { get; private set; } = ConnectionLostState.Hidden;

        public event Action Changed;

        // retry re-runs the failed step; isLoaded says whether it worked.
        public ConnectionLostModel(Func<Task> retry, Func<bool> isLoaded)
        {
            _retry = retry;
            _isLoaded = isLoaded;
        }

        // Called on ProfileController.ConnectionLost (fired for load and save failures).
        public void OnConnectionLost()
        {
            Set(ConnectionLostState.Lost);
        }

        public async Task RetryAsync()
        {
            if (State != ConnectionLostState.Lost)
            {
                return;
            }

            Set(ConnectionLostState.Connecting);
            try
            {
                await _retry();
            }
            catch (Exception)
            {
                // Falls through to the failure branch below.
            }

            // A failed retry raises ConnectionLost itself (state already Lost); make sure
            // we never stay stuck on Connecting.
            Set(_isLoaded() ? ConnectionLostState.Hidden : ConnectionLostState.Lost);
        }

        private void Set(ConnectionLostState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            Changed?.Invoke();
        }
    }
}
