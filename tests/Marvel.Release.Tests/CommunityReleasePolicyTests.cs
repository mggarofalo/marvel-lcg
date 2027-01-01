using Marvel.Tests;
using Xunit;

namespace Marvel.Release.Tests;

public sealed class CommunityReleasePolicyTests
{
    [Fact]
    public void ReleaseWorkflowHasNoPaidDesktopCredentialInputs()
    {
        string workflow = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root,
            ".github",
            "workflows",
            "release-desktop.yml"));
        string ordinaryWorkflow = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root,
            ".github",
            "workflows",
            "ci.yml"));

        Assert.DoesNotContain("${{ secrets.", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("${{ secrets.", ordinaryWorkflow, StringComparison.Ordinal);
        Assert.DoesNotContain("MACOS_CERTIFICATE", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("APPLE_API_", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("WINDOWS_CERTIFICATE", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("WINDOWS_TIMESTAMP", workflow, StringComparison.Ordinal);
        Assert.Contains("CN=Marvel Champions Community", workflow, StringComparison.Ordinal);
        Assert.Contains("desktop-macos-community", workflow, StringComparison.Ordinal);
        Assert.Contains("*-adhoc.zip", workflow, StringComparison.Ordinal);
        Assert.Contains("desktop-windows-community", workflow, StringComparison.Ordinal);
        Assert.Contains("server-linux-signed", workflow, StringComparison.Ordinal);
        Assert.Contains("sign-windows-desktop.ps1", ordinaryWorkflow, StringComparison.Ordinal);
    }

    [Fact]
    public void ReleaseWorkflowInstallsEveryPublishedArtifactInDisposableEnvironments()
    {
        string workflow = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, ".github", "workflows", "release-desktop.yml"));
        string serverUpgrade = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, "tools", "server-community-upgrade-smoke.sh"));

        Assert.Contains("macos-community-install-smoke.sh", workflow, StringComparison.Ordinal);
        Assert.Contains("windows-community-install-smoke.ps1", workflow, StringComparison.Ordinal);
        Assert.Contains("windows-portable-install-smoke.ps1", workflow, StringComparison.Ordinal);
        Assert.Contains("server-community-upgrade-smoke.sh", workflow, StringComparison.Ordinal);
        string macInstall = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, "tools", "macos-community-install-smoke.sh"));
        Assert.Contains("smoke_timeout_seconds=600", macInstall, StringComparison.Ordinal);
        Assert.Contains("kill -0 \"$app_pid\"", macInstall, StringComparison.Ordinal);
        Assert.Contains("wait \"$app_pid\"", macInstall, StringComparison.Ordinal);
        Assert.Contains("macos-install:\n    name: Install and remove macOS community artifact\n" +
            "    needs: [identity, macos-input]\n    runs-on: macos-latest\n    timeout-minutes: 30",
            workflow.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("windows-install:\n    name: Install and remove Windows community artifacts\n" +
            "    needs: [identity, windows-input, windows-community]\n    runs-on: windows-latest\n" +
            "    timeout-minutes: 30", workflow.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        foreach (string script in new[]
        {
            "macos-community-install-smoke.sh",
            "windows-community-install-smoke.ps1",
            "windows-portable-install-smoke.ps1",
        })
        {
            string content = File.ReadAllText(Path.Combine(
                RepositoryPaths.Root, "tools", script));
            Assert.Contains("--marvel-hosted-multiplayer-smoke", content,
                StringComparison.Ordinal);
            Assert.DoesNotContain("--script", content, StringComparison.Ordinal);
            Assert.DoesNotContain("--headless", content, StringComparison.Ordinal);
            if (script.EndsWith(".ps1", StringComparison.Ordinal))
            {
                Assert.Contains("AutomatedGameSmokeTimeoutMilliseconds = 600000", content,
                    StringComparison.Ordinal);
            }
        }
        Assert.Contains("needs: [identity, macos-install, windows-install, server-sign, server-install]",
            workflow, StringComparison.Ordinal);
        Assert.Contains("needs: [identity, acceptance-record, server-sign]",
            workflow, StringComparison.Ordinal);
        Assert.Contains("engine-replay-v58 · protocol 50 · save 7",
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, ".github", "workflows", "ci.yml")),
            StringComparison.Ordinal);
        Assert.Contains("engine-replay-v58 · protocol 50 · save 7", workflow,
            StringComparison.Ordinal);
        Assert.Contains("engine-replay-v58 · protocol 50 · save 7", serverUpgrade,
            StringComparison.Ordinal);
        Assert.Contains("protocol:50,save_schema:7", workflow, StringComparison.Ordinal);
        // ReleaseAcceptanceRecord requires the server provenance to name the engine's digest identity.
        Assert.Contains("state_digest:\"state-digest-v4\"", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("protocol:14", workflow, StringComparison.Ordinal);
        Assert.Contains("tar -C /source -czf - . > \"$backup\"", serverUpgrade,
            StringComparison.Ordinal);
        Assert.Contains("tar -C /target -xzf - < \"$backup\"", serverUpgrade,
            StringComparison.Ordinal);
        Assert.DoesNotContain("$(dirname \"$backup\"):/backup", serverUpgrade,
            StringComparison.Ordinal);
        Assert.Contains("wait_for_container_log()", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("did not log: $expected", serverUpgrade, StringComparison.Ordinal);
        Assert.DoesNotContain("docker logs \"$prefix-interrupted-recovery\" 2>&1 | grep",
            serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("\"stage\":\"restore\"", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("\"replay_verified\":true", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("MARVEL_HOSTED_SMOKE_CHECKPOINT_DIR", serverUpgrade,
            StringComparison.Ordinal);
        Assert.Contains("continue-after-restart", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("continue-after-upgrade", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("--export-incident -", serverUpgrade, StringComparison.Ordinal);
        Assert.Contains("marvel-server-release-candidate", serverUpgrade,
            StringComparison.Ordinal);
        Assert.DoesNotMatch(@"engine-replay-v1(?![0-9])", workflow);
        Assert.DoesNotContain("protocol:11", workflow, StringComparison.Ordinal);
    }

    [Fact]
    public void ReleaseMatrixRequiresTheCurrentSchemaAndPreservesUnsupportedSaves()
    {
        string matrix = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, "docs", "release-test-matrix.md"));
        Assert.Contains("Empty schema `7` volume", matrix, StringComparison.Ordinal);
        Assert.Contains("Unsupported save schema", matrix, StringComparison.Ordinal);
        Assert.Contains("quarantine", matrix, StringComparison.Ordinal);

    }

    [Fact]
    public void ReleaseWorkflowPublishesOneValidatedAcceptanceRecordAndItsEvidence()
    {
        string workflow = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, ".github", "workflows", "release-desktop.yml"))
            .ReplaceLineEndings("\n");
        string serverGuide = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, "docs", "server.md"))
            .ReplaceLineEndings("\n");

        Assert.Contains("acceptance-record:", workflow, StringComparison.Ordinal);
        Assert.Contains("Marvel.Release.csproj", workflow, StringComparison.Ordinal);
        Assert.Contains("--artifacts \"$RUNNER_TEMP/release-candidate\"", workflow,
            StringComparison.Ordinal);
        Assert.Contains("release-candidate-server-evidence", workflow, StringComparison.Ordinal);
        Assert.Contains("release-candidate-record", workflow, StringComparison.Ordinal);
        Assert.Contains("MarvelChampions-*-acceptance.json", workflow, StringComparison.Ordinal);
        // The exact version belongs to the workflow alone, so that a cosign
        // update is one edit. This only requires that one is pinned.
        Assert.Matches(@"cosign-release: v\d+\.\d+\.\d+\n", workflow);
        Assert.Contains("cosign sign --yes --bundle \"$bundle\" \"$reference\"", workflow,
            StringComparison.Ordinal);
        Assert.DoesNotContain("cosign verify \\\n            --bundle", workflow,
            StringComparison.Ordinal);
        Assert.Contains(
            "Select-String -LiteralPath $serverLog -Pattern 'server.listener.started' -SimpleMatch -Quiet",
            workflow,
            StringComparison.Ordinal);
        Assert.DoesNotContain("Select-String $serverLog -SimpleMatch", workflow,
            StringComparison.Ordinal);
        Assert.DoesNotContain("cosign verify \\\n  --bundle", serverGuide,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SupportedReleaseMatrixNamesCompatibilityTrustAndFailureCases()
    {
        string matrix = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root, "docs", "release-test-matrix.md"));

        foreach (string required in new[]
        {
            "macOS desktop ZIP",
            "Windows community MSIX",
            "Windows portable ZIP",
            "Linux server forward upgrade",
            "Linux server backup restore",
            "Linux server interrupted candidate",
            "Linux server downgrade",
            "unsupported_downgrade",
            "engine-replay-v58",
            "protocol `50`",
            "TrustedPeople",
        })
        {
            Assert.Contains(required, matrix, StringComparison.Ordinal);
        }
        Assert.Contains("No row claims Apple notarization", matrix, StringComparison.Ordinal);
        Assert.Contains("CA-backed Authenticode", matrix, StringComparison.Ordinal);
    }

    [Fact]
    public void MacArtifactReplacesInheritedIdentityWithAdHocSigning()
    {
        string script = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root,
            "tools",
            "build-macos-desktop.sh"));

        Assert.Contains("--sign - --timestamp=none", script, StringComparison.Ordinal);
        Assert.Contains("codesign --verify --deep --strict", script, StringComparison.Ordinal);
        Assert.Contains("-macos-adhoc.zip", script, StringComparison.Ordinal);
        Assert.DoesNotContain("MACOS_SIGNING_IDENTITY", script, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsCommunitySigningCannotExportOrRetainThePrivateKey()
    {
        string script = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root,
            "tools",
            "sign-windows-desktop.ps1"));

        Assert.Contains("-KeyExportPolicy NonExportable", script, StringComparison.Ordinal);
        Assert.Contains("Add-PublicCertificateToStore", script, StringComparison.Ordinal);
        Assert.Contains("TrustedPeople", script, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "Add-PublicCertificateToStore $publicStoreCertificate Root",
            script,
            StringComparison.Ordinal);
        Assert.Contains("-DeleteKey", script, StringComparison.Ordinal);
        Assert.Contains("ephemeral signing key cleanup failed", script, StringComparison.Ordinal);
        Assert.Contains("expected self-signed trust verdict", script, StringComparison.Ordinal);
        Assert.Contains("& $signTool sign /fd SHA256 /sha1", script, StringComparison.Ordinal);
        Assert.Contains("input was proven signature-free", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Export-PfxCertificate", script, StringComparison.Ordinal);
        Assert.DoesNotContain("/tr", script, StringComparison.Ordinal);
        Assert.DoesNotContain("TimestampUrl", script, StringComparison.Ordinal);
    }

    [Fact]
    public void ReleasePageWarnsBeforePublishingCommunityArtifacts()
    {
        string workflow = File.ReadAllText(Path.Combine(
            RepositoryPaths.Root,
            ".github",
            "workflows",
            "release-desktop.yml"));

        Assert.Contains("the macOS app is not notarized", workflow, StringComparison.Ordinal);
        Assert.Contains("self-signed certificate", workflow, StringComparison.Ordinal);
        Assert.Contains("portable ZIP is unsigned", workflow, StringComparison.Ordinal);
        Assert.Contains("Verify the attached SHA-256 files", workflow, StringComparison.Ordinal);
    }
}
