using System;
using System.Threading.Tasks;

namespace DoomScroller.UI
{
    // Profile's Log out flow: tap -> confirm -> logout. A refused logout (the pending save
    // could not be flushed) shows a message and the player stays logged in.
    public sealed class LogoutConfirmModel
    {
        public const string ConfirmText = "Log out? Your progress stays on your account.";
        public const string RefusedText = "Can't log out while offline. Your latest progress isn't saved yet.";

        private readonly Func<Task<bool>> _logout;

        public bool ConfirmVisible { get; private set; }
        public bool Busy { get; private set; }
        public string Error { get; private set; } = "";

        public event Action Changed;

        public LogoutConfirmModel(Func<Task<bool>> logout)
        {
            _logout = logout;
        }

        public void Request()
        {
            if (Busy)
            {
                return;
            }

            ConfirmVisible = true;
            Error = "";
            Changed?.Invoke();
        }

        public void Cancel()
        {
            if (Busy)
            {
                return;
            }

            ConfirmVisible = false;
            Changed?.Invoke();
        }

        // True when logged out (the account screen takes over).
        public async Task<bool> ConfirmAsync()
        {
            if (!ConfirmVisible || Busy)
            {
                return false;
            }

            Busy = true;
            Changed?.Invoke();
            bool ok;
            try
            {
                ok = await _logout();
            }
            catch (Exception)
            {
                ok = false;
            }

            Busy = false;
            ConfirmVisible = false;
            Error = ok ? "" : RefusedText;
            Changed?.Invoke();
            return ok;
        }
    }
}
