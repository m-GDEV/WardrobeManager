# For AI agents

WardrobeManager is a self-hosted app to keep track of your clothes and plan outfits. `CLAUDE.md` is a link to this file.

**Read [docs/CONTRIBUTING.md](docs/CONTRIBUTING.md) before changing anything.** It has the rules for tickets, branches, commits, pull requests, API versions, validation and screens, and the commands to run and test everything. [docs/TESTING.md](docs/TESTING.md) says which tests to write. If this file disagrees with them, they win.

## How it fits together
* `backend/` is the server: C#, ASP.NET Core Minimal API, EF Core and SQLite. Each action is one file, `Features/<Feature>/<Action>.cs`, and gets mapped in `Program.cs`.
* `frontend/` is one Expo app (TypeScript) for Android and the website. A file ending in `.web.ts` replaces the one without `.web` on the website.
* They only share the API description, `backend/api.json`. The app's types, form checks and version number are generated from it.
* The website logs in with a cookie, the phone app with tokens.
* One Docker image holds the server and the website. The database, photos and login keys are in its data folder.

## Never
* Push to `master`, merge a pull request, or make a release. The maintainer does that.
* Skip commit signing.
* Edit generated files by hand: `backend/api.json`, `*.gen.ts`, or the snapshot in `Data/Migrations/`.
* Edit a migration that is already on `master`.
* Delete or overwrite someone's data, original photos, Docker volumes, or a worktree you didn't create.
* Commit private notes, server addresses, keys or personal details. This repository is public.

## Easy to get wrong
* SQLite can't add a check constraint or foreign key to an existing table, so EF rebuilds the table. That takes several transactions, and EF warns that it "cannot be executed in a transaction". Moving it to a separate migration doesn't make it atomic.
* Every row belongs to a user. Filter by the logged-in user in every query, and test that someone else's item can't be reached.
* The Docker image needs Docker's buildx plugin. Without it, the build fails on `BUILDPLATFORM`.
* Expo Go hides problems with native packages. After adding one, the app has to be built as an APK too.
* In a stack, a fix goes in the lowest pull request that has the problem. The ones above are rebased.

## Working with the maintainer
* If a decision isn't covered, ask. A question that wasn't answered is still open, so never write down an assumed answer.
* Check a command before giving it to someone, and say what you didn't test.
* New project rules go into `docs/CONTRIBUTING.md`, through a pull request.
* Clean up your own worktrees, containers and temporary files when you're done.
