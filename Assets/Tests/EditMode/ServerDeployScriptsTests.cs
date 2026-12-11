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
    public class ServerDeployScriptsTests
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
        public void CheckEnv_RejectsJwtKeyOf31Characters()
        {
            WriteEnv(new string('Q', 31));
            var r = RunCheckEnv();
            Assert.AreNotEqual(0, r.ExitCode, "31-char JWT key is one short of the minimum");
            StringAssert.Contains("at least 32 characters", r.Stderr);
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

        // ---- criterion 3: restore script input handling (no Postgres here; round trip is manual) -

        // ---- criterion 5: prod compose and env example hold no secrets and no dev-only flags ----

        static readonly string[] ProdComposeFiles = { "Server/docker-compose.prod.yml", "Server/.env.production.example", "Server/Caddyfile" };

        // ---- criterion 4: shellcheck -----------------------------------------------------------

    }
}
