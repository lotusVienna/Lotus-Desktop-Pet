# GitHub repository setup

Create a new repository under the `lotusVienna` account:

- Repository: `lotus-desktop-pet`
- Visibility: Public (recommended for the current GitHub Actions release workflow)
- Initialize with README: Off
- Add `.gitignore`: Off
- Choose a license: None for now

Then upload the **contents** of this folder to the repository root (do not create an extra nested `lotus-desktop-pet/` directory). The project already contains its README, `.gitignore`, and Windows build workflow.

After the first push to `main`, open **Actions → Build and release Windows app** and confirm the build succeeds. Do not create a version tag until the first Windows build and a local runtime test pass.

The updater is configured for `https://github.com/lotusVienna/lotus-desktop-pet`. If the repository owner changes, update `RepositoryOwner` in `src/LotusDesktopPet/UpdateService.cs` before publishing.
