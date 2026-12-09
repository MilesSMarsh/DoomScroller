# 040 — Account screen: blocking register / log in, log out from Profile

**Owner:** ui-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 3)
**Depends on:** 039

## Goal
On first launch, and whenever the saved login is missing or rejected, a full-screen
account screen blocks the game until the player registers or logs in; from the Profile
screen they can log out.

## Acceptance criteria
- [ ] A full-screen account screen on the single overlay canvas (built at runtime like
      `ConnectionLostView`, no scene edit; no world-space) shows whenever 039 reports
      "login required" — first launch, expired/invalid token, after logout — covers the
      feed and swallows taps, with no Close or skip. Fields Username / Password (masked),
      buttons Create account and Log in, and a line that there is no password reset
      during testing. Hidden once logged in; never shown in the offline build.
- [ ] A saved valid token skips the screen entirely (no flash of it at startup).
- [ ] Profile screen gets "Logged in as <username>" and a Log out button with a confirm
      ("Log out? Your progress stays on your account."); confirming logs out and the
      account screen appears. A refused logout (039's offline error) shows a message and
      stays logged in.
- [ ] Buttons disable while a request is in flight; each 039 error shows a one-line
      message on the screen; success hides the screen and the feed shows the profile.
- [ ] Ordering with the connection-lost screen: an offline error on register/log in shows
      on the account screen, not the connection-lost blocker.
- [ ] Input works with the iOS keyboard and in desktop/mobile browsers (TMP_InputField;
      screen stays inside the safe area / above the keyboard).
- [ ] Screen state logic in a plain C# model with EditMode tests (shown/hidden per login
      state, busy state, error text per error kind, logout confirm routing).
- [ ] Full `tools/run-editmode-tests.sh` passes.
- [ ] (manual, Miles) Editor + dev server, fresh PlayerPrefs: the screen blocks the feed;
      create an account and play; restart — no screen; log out, log in again — the same
      progress returns.

## Context
- Memory: memory/systems.md (Profile and progression, Save and persistence), memory/ui-style.md
- May read: `Assets/Scripts/Inventory/ProfileView.cs`, `Assets/Scripts/UI/ConnectionLostView.cs`,
  `Assets/Scripts/UI/ConnectionLostModel.cs`, `Assets/Scripts/UI/SafeAreaController.cs`,
  `Assets/Scripts/Network/IServerClient.cs`, spec 039
- May write: `Assets/Scripts/UI/` (new AccountScreen view + model), `Assets/Scripts/Inventory/ProfileView.cs`
  (username line + Log out button), `Assets/Tests/EditMode/`

## Out of scope
- Styling (042 applies the in-house kit to this screen), password reset (none during
  testing; email reset before soft launch), account deletion, Sign in with Game Center
  (later, iOS-only).

## Notes
- Decided (Miles, 2026-12-06): username + password accounts; login mandatory on iOS and
  web, no guest play.
- Greybox: build it greybox like `ConnectionLostView`, with plain named elements so 042's
  ui-stylist can swap in the in-house Doom Scroller kit (`Assets/UI/Kit/`, recorded in
  `memory/ui-style.md`) without layout or behaviour changes; 042 depends on this task.
- Built: AccountScreenView/Model + LogoutConfirmModel (Assets/Scripts/UI), Profile gets "Logged in as" + Log out (hidden in the offline build). A 401 on a fight commit now shows the account screen: `ProfileController.ReportConnectionLost` is a no-op while login is required, and the fight resumes on `Loaded` after login.
- Question for Miles: I used UGUI `InputField` (not `TMP_InputField`) because the project has no TextMesh Pro essentials/font asset imported and the greybox uses legacy `Text`; switch in 042 with the kit font?
- [x] Checked: EditMode suite passes (705).
- [ ] (manual, Miles) iOS keyboard and mobile-browser keyboard: fields stay visible while typing (content is top-anchored inside the safe area; WebGL mobile keyboard may need a plugin).
- [ ] (manual, Miles) Log out from Profile -> confirm -> account screen; offline-refused logout shows a message and stays logged in; expire the token mid-fight -> account screen, then the fight resumes after login.
- Approved for merge (Miles, 2026-12-06).
