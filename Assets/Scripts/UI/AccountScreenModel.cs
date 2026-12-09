using System;
using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;

namespace DoomScroller.UI
{
    // Plain C# state for the blocking account screen: visible only while login is required,
    // busy while a request is in flight, one error line per failure kind.
    public sealed class AccountScreenModel
    {
        public const string EmptyFieldsMessage = "Enter a username and a password.";

        private readonly Func<string, string, Task<AuthResult>> _register;
        private readonly Func<string, string, Task<AuthResult>> _login;

        public bool Visible { get; private set; }
        public bool Busy { get; private set; }
        public string Error { get; private set; } = "";

        public event Action Changed;

        public AccountScreenModel(Func<string, string, Task<AuthResult>> register, Func<string, string, Task<AuthResult>> login)
        {
            _register = register;
            _login = login;
        }

        // Unknown (startup, before the saved token is checked) stays hidden: no flash.
        public void OnAccountState(AccountState state)
        {
            Visible = state == AccountState.LoginRequired;
            if (!Visible)
            {
                Error = "";
                Busy = false;
            }

            Changed?.Invoke();
        }

        public Task<AuthResult> RegisterAsync(string username, string password) => SubmitAsync(_register, username, password);

        public Task<AuthResult> LoginAsync(string username, string password) => SubmitAsync(_login, username, password);

        private async Task<AuthResult> SubmitAsync(Func<string, string, Task<AuthResult>> call, string username, string password)
        {
            if (Busy)
            {
                return new AuthResult(AuthError.Offline);
            }

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                Error = EmptyFieldsMessage;
                Changed?.Invoke();
                return new AuthResult(AuthError.Invalid);
            }

            Busy = true;
            Error = "";
            Changed?.Invoke();

            AuthResult result;
            try
            {
                result = await call(username.Trim(), password);
            }
            catch (Exception)
            {
                result = new AuthResult(AuthError.Offline);
            }

            Busy = false;
            // On success the controller's LoggedIn state hides the screen; keep it clean either way.
            Error = result.Ok ? "" : MessageFor(result.Error);
            Changed?.Invoke();
            return result;
        }

        public static string MessageFor(AuthError error)
        {
            switch (error)
            {
                case AuthError.None: return "";
                case AuthError.Taken: return "That username is taken.";
                case AuthError.Invalid: return "Username or password isn't valid. Check the length and characters.";
                case AuthError.WrongCredentials: return "Wrong username or password.";
                case AuthError.RateLimited: return "Too many attempts. Wait a bit and try again.";
                default: return "Can't reach the server. Check your connection and try again.";
            }
        }
    }
}
