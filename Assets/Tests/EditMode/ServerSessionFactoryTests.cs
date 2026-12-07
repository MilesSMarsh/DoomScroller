using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class ServerSessionFactoryTests
    {
        [Test]
        public void CreateClient_NotOffline_IsServerClient_OnEveryPlatform()
        {
            Assert.IsInstanceOf<ServerClient>(ServerSession.CreateClient(false));
        }

        [Test]
        public void CreateClient_Offline_IsLocalServerClient()
        {
            Assert.IsInstanceOf<LocalServerClient>(ServerSession.CreateClient(true));
        }

        [Test]
        public void ProjectBuild_IsNotOfflineByDefault()
        {
            Assert.IsFalse(ServerSession.OfflineBuild);
        }

        [Test]
        public void WebGlArgs_Validation()
        {
            Assert.IsNotNull(DoomScroller.Editor.BuildScript.ValidateWebGlArgs(true, false, null));
            Assert.IsNotNull(DoomScroller.Editor.BuildScript.ValidateWebGlArgs(true, false, "http://x"));
            Assert.IsNull(DoomScroller.Editor.BuildScript.ValidateWebGlArgs(true, false, "https://api.fealtygames.net"));
            Assert.IsNotNull(DoomScroller.Editor.BuildScript.ValidateWebGlArgs(false, true, "https://x"));
            Assert.IsNull(DoomScroller.Editor.BuildScript.ValidateWebGlArgs(false, true, null));
        }
    }
}
