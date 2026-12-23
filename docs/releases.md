# Release publishing

GitHub Releases are the distribution channel for the complete installer. The native model and installer are too large for ordinary GitHub repository files. Keep tools/ and dist/ out of Git.

## Prepare a release

1. Set the version in SocBot.iss and update CHANGELOG.md.
2. Run the checks in the [development guide](development.md).
3. Build the installer with Build-Installer.ps1.
4. Run Prepare-Release.ps1 to stage a consistently named download and checksum.
5. Review third-party notices, licensing and the unsigned installer before distributing it.

The staged files are dist/release/SocBot-Setup.exe and dist/release/SocBot-Setup.exe.sha256.

## Configure the repository link

After creating the repository, run

~~~powershell
.\Set-RepositoryLinks.ps1 -Repository 'OWNER/REPOSITORY'
~~~

This replaces the download URL in README.md. Commit the change with the repository source. The README link points to the SocBot-Setup.exe asset of the latest published release.

## Publish

Create a GitHub release for the matching version tag and attach both staged files as release assets. Mark it as the latest release when appropriate. Verify the README download and checksum after publishing.

GitHub documents direct asset links in [Linking to releases](https://docs.github.com/en/repositories/releasing-projects-on-github/linking-to-releases). Publishing requires repository access and is a separate action from building locally.
