# Code signing policy

**Current status.** Clipdock v1.0.0 is unsigned. No certificate provider has approved this release. The product name and version embedded in later builds are informational. Only a valid digital signature identifies the verified Windows publisher.

## Responsibility

The [repository owner](https://github.com/chippi-cmyk) maintains the source and build scripts, reviews proposed changes and is responsible for release approval. Outside changes must be reviewed before inclusion. Any future signing request requires explicit approval by the maintainer. Signing access requires multifactor authentication on the repository and signing accounts.

## Release verification

1. Review the intended commit and all changes to the build scripts.
2. Build the Windows executable from that commit with the [Windows workflow](.github/workflows/windows-build.yml) on a GitHub-hosted runner. Confirm the Clipdock product name and release version. A workflow artifact marked unsigned is for review only.
3. Once a trusted signing service has approved the project, submit only the project's own executable from the verified build. Review the source revision, build and requested artifact before approving. Never sign third-party executables with the project's signing certificate.
4. Verify the signed file's Authenticode status, publisher and timestamp before distributing it as signed. Compute final checksums after signing and publish them with the release.

Checksums help detect differences between files. They do not verify publisher identity. Keep Windows security checks enabled.

See the [privacy policy](PRIVACY.md) for network access and local storage.
