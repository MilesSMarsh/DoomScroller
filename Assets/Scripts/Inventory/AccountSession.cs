using System;
using System.Threading.Tasks;
using DoomScroller.Network;

namespace DoomScroller.Inventory
{
    // Plain C# register/login/logout/startup logic behind ProfileController. The controller
    // supplies what touches Unity objects: applying a loaded profile and clearing it on logout.
    public sealed class AccountSession
    {
        private readonly IServerClient _client;
        private readonly ProfileSync _sync;
        private readonly Action<ProfileLoadOutcome, bool> _applyLoaded; // outcome, keepLocal
        private readonly Action _clearLocalProfile;
        private readonly Action _raiseLoaded;

        private string _loadedPlayerId;

        public AccountState State { get; private set; } = AccountState.Unknown;
        public event Action<AccountState> StateChanged;

        public AccountSession(IServerClient client, ProfileSync sync, Action<ProfileLoadOutcome, bool> applyLoaded,
            Action clearLocalProfile, Action raiseLoaded)
        {
            _client = client;
            _sync = sync;
            _applyLoaded = applyLoaded;
            _clearLocalProfile = clearLocalProfile;
            _raiseLoaded = raiseLoaded;
        }

        public void SetState(AccountState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }

        public async Task RunStartupAsync()
        {
            // A save that failed leaves local changes the server never saw; keep them
            // (the retry re-sends them) rather than applying the server copy over them.
            var keepLocal = _sync.HasPendingSave;
            _sync.Reset();
            var outcome = await _sync.LoadAsync();
            if (outcome == ProfileLoadOutcome.Failed)
            {
                return; // never start a fresh profile over the server's
            }

            if (outcome == ProfileLoadOutcome.LoginRequired)
            {
                SetState(AccountState.LoginRequired);
                return;
            }

            _applyLoaded(outcome, keepLocal);
            _loadedPlayerId = _client.PlayerId;
            SetState(AccountState.LoggedIn);
            _raiseLoaded();
            if (outcome == ProfileLoadOutcome.New)
            {
                _sync.RequestSave();
                _sync.Flush();
            }
        }

        // Register: the server's new-player response starts a fresh profile.
        public async Task<AuthResult> RegisterAsync(string username, string password)
        {
            var result = await _client.RegisterAsync(username, password);
            if (result.Ok)
            {
                _sync.DiscardPending();
                await RunStartupAsync();
            }

            return result;
        }

        // Login: loads that player's profile. Unsaved changes made as another player are dropped.
        public async Task<AuthResult> LoginAsync(string username, string password)
        {
            var result = await _client.LoginAsync(username, password);
            if (result.Ok)
            {
                if (result.PlayerId != _loadedPlayerId)
                {
                    _sync.DiscardPending();
                }

                await RunStartupAsync();
            }

            return result;
        }

        // Saves pending progress first; false (and still logged in) when that save fails.
        public async Task<bool> LogoutAsync()
        {
            if (!await _sync.FlushAsync())
            {
                return false;
            }

            _client.Logout();
            _sync.DiscardPending();
            _sync.Reset();
            _loadedPlayerId = null;
            _clearLocalProfile();
            SetState(AccountState.LoginRequired);
            return true;
        }
    }
}
