using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA coverage for docs/tasks/034-qa-server-deploy.md. The shell tools are run for real under bash
    // against throwaway trees in the system temp folder (never Server/.env, never the repo's git state).
    // Docker and ssh are not touched: backup uses a fake `docker` on PATH; deploy is only run far enough
    // to hit the dirty-tree refusal, which exits before any ssh call.
    public class ServerDeployScriptsQaTests
    {
        const string StrongSecret = "ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZabcd"; // 48 chars, no placeholder

        string _tmp;

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        [SetUp]
        public void SetUp()
        {
            _tmp = Path.Combine(Path.GetTempPath(), "ds-qa-034-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tmp);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tmp)) Directory.Delete(_tmp, true);
        }

        // ---- helpers -------------------------------------------------------------------------

        struct RunResult
        {
            public int ExitCode;
            public string Stdout;
            public string Stderr;
        }

        static RunResult RunProcess(string fileName, string workDir, IEnumerable<string> args,
            IDictionary<string, string> env = null)
        {
            var psi = new System.Diagnostics.ProcessStartInfo(fileName)
            {
                WorkingDirectory = workDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            if (env != null)
                foreach (var kv in env) psi.Environment[kv.Key] = kv.Value;

            using (var p = System.Diagnostics.Process.Start(psi))
            {
                var err = p.StandardError.ReadToEndAsync();
                var outp = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return new RunResult { ExitCode = p.ExitCode, Stdout = outp, Stderr = err.Result };
            }
        }

        // Copies one repo tool into <tmp>/tools/ so $(dirname $0)/../Server resolves inside the throwaway tree.
        string CopyTool(string name)
        {
            var toolsDir = Path.Combine(_tmp, "tools");
            Directory.CreateDirectory(toolsDir);
            var dst = Path.Combine(toolsDir, name);
            File.Copy(Path.Combine(ProjectRoot, "tools", name), dst, true);
            return dst;
        }

        string ServerDir()
        {
            var dir = Path.Combine(_tmp, "Server");
            Directory.CreateDirectory(dir);
            return dir;
        }

        void WriteEnv(string jwt, string pgPassword = "pg-" + "ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ",
            string domain = "api.example.test", string email = "ops@example.test")
        {
            File.WriteAllText(Path.Combine(ServerDir(), ".env"),
                "SERVER_DOMAIN=" + domain + "\n" +
                "ACME_EMAIL=" + email + "\n" +
                "POSTGRES_USER=doomscroller\n" +
                "POSTGRES_PASSWORD=" + pgPassword + "\n" +
                "POSTGRES_DB=doomscroller\n" +
                "JWT_SIGNING_KEY=" + jwt + "\n" +
                "BACKUP_KEEP_DAYS=7\n");
        }

        RunResult RunCheckEnv()
        {
            var script = CopyTool("server-check-env.sh");
            return RunProcess("bash", _tmp, new[] { script });
        }

        static string ReadRepoFile(string rel) => File.ReadAllText(Path.Combine(ProjectRoot, rel));

        // ---- criterion 4: server-check-env.sh rejects change-me and short JWT keys ------------

        [Test]
        public void CheckEnv_AcceptsCompleteProductionEnv()
        {
            WriteEnv(StrongSecret);
            var r = RunCheckEnv();
            Assert.AreEqual(0, r.ExitCode, "expected success. stderr: " + r.Stderr);
        }

        [Test]
        public void CheckEnv_RejectsChangeMeJwtSigningKey()
        {
            WriteEnv("change-me-" + StrongSecret);
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode, "change-me JWT key must fail the check");
            StringAssert.Contains("JWT_SIGNING_KEY still contains change-me", r.Stderr);
        }

        [Test]
        public void CheckEnv_RejectsChangeMePostgresPassword()
        {
            WriteEnv(StrongSecret, pgPassword: "change-me-pg");
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode, "change-me Postgres password must fail the check");
            StringAssert.Contains("POSTGRES_PASSWORD still contains change-me", r.Stderr);
        }

        [Test]
        public void CheckEnv_RejectsJwtKeyOf31Characters()
        {
            WriteEnv(new string('Q', 31));
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode, "31-char JWT key is one short of the minimum");
            StringAssert.Contains("at least 32 characters", r.Stderr);
        }

        [Test]
        public void CheckEnv_AcceptsJwtKeyOf_ExactlyThirtyTwoCharacters()
        {
            WriteEnv(new string('Q', 32));
            var r = RunCheckEnv();
            Assert.AreEqual(0, r.ExitCode, "32-char JWT key is the minimum and must pass. stderr: " + r.Stderr);
        }

        [Test]
        public void CheckEnv_RejectsMissingEnvFile()
        {
            ServerDir(); // directory exists, .env does not
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode);
            StringAssert.Contains("Missing", r.Stderr);
        }

        [Test]
        public void CheckEnv_RejectsEmptyServerDomain()
        {
            WriteEnv(StrongSecret, domain: "");
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode);
            StringAssert.Contains("SERVER_DOMAIN is empty", r.Stderr);
        }

        // ---- criterion 4: deploy-server.sh refuses a dirty tree -------------------------------

        [Test]
        public void Deploy_RefusesDirtyServerTree_BeforeAnySsh()
        {
            // Throwaway git repo with the same paths deploy-server.sh checks.
            var git = new Func<string[], RunResult>(args => RunProcess("git", _tmp, args,
                new Dictionary<string, string> { ["GIT_CONFIG_GLOBAL"] = "/dev/null", ["GIT_CONFIG_NOSYSTEM"] = "1" }));
            git(new[] { "init", "-q" });
            Directory.CreateDirectory(Path.Combine(_tmp, "Server"));
            Directory.CreateDirectory(Path.Combine(_tmp, "Assets", "Scripts", "CombatCore"));
            File.WriteAllText(Path.Combine(_tmp, "Server", "Program.cs"), "// v1\n");
            File.WriteAllText(Path.Combine(_tmp, "Assets", "Scripts", "CombatCore", "Core.cs"), "// v1\n");
            var script = CopyTool("deploy-server.sh");
            git(new[] { "add", "-A" });
            var commit = git(new[] { "-c", "user.name=qa", "-c", "user.email=qa@example.invalid", "commit", "-q", "-m", "init" });
            Assert.AreEqual(0, commit.ExitCode, "setup commit failed: " + commit.Stderr);

            // Dirty a tracked file under Server/. The script must refuse before it touches ssh.
            File.WriteAllText(Path.Combine(_tmp, "Server", "Program.cs"), "// v2 uncommitted\n");

            var r = RunProcess("bash", _tmp, new[] { script, "qa@unused.invalid" });
            Assert.AreEqual(1, r.ExitCode, "dirty Server/ tree must exit 1. stdout: " + r.Stdout + " stderr: " + r.Stderr);
            StringAssert.Contains("Uncommitted changes under Server/", r.Stderr);
            StringAssert.DoesNotContain("== shipping", r.Stdout);
        }

        // ---- criterion 3: backup rotation keeps the newest and drops dumps older than keep ----

        const string FakeDockerScript = "#!/usr/bin/env bash\n# QA fake: stands in for `docker compose ... exec -T postgres pg_dump`.\necho fake-dump-bytes\n";

        RunResult RunBackup(string backupDir, string keepDays)
        {
            var binDir = Path.Combine(_tmp, "bin");
            Directory.CreateDirectory(binDir);
            var docker = Path.Combine(binDir, "docker");
            File.WriteAllText(docker, FakeDockerScript);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("chmod", "+x " + docker)
            { UseShellExecute = false }).WaitForExit();

            var script = CopyTool("server-backup.sh");
            ServerDir(); // backup cds into Server/ and sources .env only if present
            var path = binDir + ":" + Environment.GetEnvironmentVariable("PATH");
            return RunProcess("bash", _tmp, new[] { script },
                new Dictionary<string, string>
                {
                    ["PATH"] = path,
                    ["BACKUP_DIR"] = backupDir,
                    ["BACKUP_KEEP_DAYS"] = keepDays,
                });
        }

        static string MakeDump(string dir, string stamp, double ageDays)
        {
            var p = Path.Combine(dir, "doomscroller-" + stamp + ".dump");
            File.WriteAllText(p, "old dump");
            File.SetLastWriteTimeUtc(p, DateTime.UtcNow.AddDays(-ageDays));
            return p;
        }

        [Test]
        public void Backup_CreatesDump_AndDeletesDumpsOlderThanKeepDays_KeepingRecent()
        {
            var dir = Path.Combine(_tmp, "backups");
            Directory.CreateDirectory(dir);
            var old = MakeDump(dir, "20250101T030000Z", 30);
            var borderline = MakeDump(dir, "20250601T030000Z", 3);
            var r = RunBackup(dir, "7");

            Assert.AreEqual(0, r.ExitCode, "backup failed. stderr: " + r.Stderr);
            Assert.IsFalse(File.Exists(old), "30-day-old dump must be deleted with BACKUP_KEEP_DAYS=7");
            Assert.IsTrue(File.Exists(borderline), "3-day-old dump is inside the 7-day window and must stay");
            var created = Directory.GetFiles(dir, "doomscroller-*.dump");
            Assert.AreEqual(2, created.Length, "expected the new dump plus the 3-day-old one");
        }

        [Test]
        public void Backup_KeepsNewestDump_EvenWhenItIsOlderThanKeepDays()
        {
            var dir = Path.Combine(_tmp, "backups");
            Directory.CreateDirectory(dir);
            // Both pre-existing dumps are past the window. The fresh dump created by the run is newest,
            // so both old ones are eligible for deletion; the run must still succeed and keep the new one.
            var oldA = MakeDump(dir, "20240101T030000Z", 400);
            var oldB = MakeDump(dir, "20240201T030000Z", 370);
            var r = RunBackup(dir, "7");

            Assert.AreEqual(0, r.ExitCode, "backup failed. stderr: " + r.Stderr);
            Assert.IsFalse(File.Exists(oldA));
            Assert.IsFalse(File.Exists(oldB));
            var remaining = Directory.GetFiles(dir, "doomscroller-*.dump");
            Assert.AreEqual(1, remaining.Length, "only the newest dump should remain");
            Assert.Greater(new FileInfo(remaining[0]).Length, 0L, "newest dump must be non-empty");
        }

        // ---- criterion 3: restore script input handling (no Postgres here; round trip is manual) -

        [Test]
        public void Restore_RejectsMissingDumpFile()
        {
            CopyTool("server-restore.sh");
            var r = RunProcess("bash", _tmp, new[] { Path.Combine(_tmp, "tools", "server-restore.sh"), Path.Combine(_tmp, "nope.dump") });
            Assert.AreEqual(1, r.ExitCode);
            StringAssert.Contains("No such dump", r.Stderr);
        }

        [Test]
        public void Restore_RequiresDumpArgument()
        {
            CopyTool("server-restore.sh");
            var r = RunProcess("bash", _tmp, new[] { Path.Combine(_tmp, "tools", "server-restore.sh") });
            Assert.AreNotEqual(0, r.ExitCode);
            StringAssert.Contains("usage: server-restore.sh", r.Stderr);
        }

        // ---- criterion 5: prod compose and env example hold no secrets and no dev-only flags ----

        static readonly string[] ProdComposeFiles = { "Server/docker-compose.prod.yml", "Server/.env.production.example", "Server/Caddyfile" };

        [Test]
        public void ProdFiles_HaveNoDevOnlyFlags()
        {
            foreach (var f in ProdComposeFiles)
                StringAssert.DoesNotContain("PLATFORM_AUTH_DEV", ReadRepoFile(f), f);
        }

        [Test]
        public void ProdCompose_PublishesOnlyHttpAndHttpsPorts()
        {
            var published = Regex.Matches(ReadRepoFile("Server/docker-compose.prod.yml"), @"""(\d+):\d+")
                .Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(s => s).ToArray();
            CollectionAssert.AreEqual(new[] { "443", "80" }, published,
                "only 80 and 443 may be published; 5432 (postgres) and 8080 (server) must stay internal");
        }

        [Test]
        public void ProdEnvExample_CarriesOnlyPlaceholderSecrets()
        {
            var lines = ReadRepoFile("Server/.env.production.example")
                .Split('\n').Where(l => !l.TrimStart().StartsWith("#") && l.Contains("=")).ToArray();
            foreach (var key in new[] { "POSTGRES_PASSWORD", "JWT_SIGNING_KEY" })
            {
                var line = lines.FirstOrDefault(l => l.StartsWith(key + "="));
                Assert.IsNotNull(line, key + " missing from example");
                StringAssert.StartsWith("change-me", line.Substring(key.Length + 1).Trim(), key + " must be a placeholder");
            }
        }

        // ---- criterion 4: shellcheck -----------------------------------------------------------

        [Test]
        public void ServerScripts_PassShellcheck()
        {
            var which = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("which", "shellcheck")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true });
            which.WaitForExit();
            if (which.ExitCode != 0)
                Assert.Inconclusive("shellcheck not installed on this machine; criterion 4 (shellcheck part) not verified here.");

            var toolsDir = Path.Combine(ProjectRoot, "tools");
            var files = Directory.GetFiles(toolsDir, "server-*.sh").Append(Path.Combine(toolsDir, "deploy-server.sh")).ToArray();
            var r = RunProcess("shellcheck", ProjectRoot, files);
            Assert.AreEqual(0, r.ExitCode, "shellcheck findings:\n" + r.Stdout + r.Stderr);
        }

        // Findings from the QA run recorded in the spec's "QA results" section. These are codified
        // explicitly so the gap stays visible even on machines without shellcheck installed.
        [Test]
        public void ServerScripts_KnownShellcheckFindings_AreFixed()
        {
            var backup = ReadRepoFile("tools/server-backup.sh");
            var restore = ReadRepoFile("tools/server-restore.sh");
            StringAssert.Contains("# shellcheck source=/dev/null", backup,
                "server-backup.sh:6 SC1090 (non-constant source) needs the source directive");
            StringAssert.Contains("# shellcheck source=/dev/null", restore,
                "server-restore.sh:8 SC1090 (non-constant source) needs the source directive");
            StringAssert.DoesNotContain("for i in", restore,
                "server-restore.sh:14 SC2034 unused loop variable `i` should be `_`");
        }
    }
}
