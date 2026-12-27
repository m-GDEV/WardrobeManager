# Contributing

**Code contributions are paused until 1.0 is out**, because the app is still taking shape. Ideas and bug reports are very welcome: please [open an issue](https://github.com/m-GDEV/WardrobeManager/issues/new).

The rules below apply to everyone who works on the project, AI agents included. Contributions are accepted under the project's licence, AGPL 3.0.

## Workflow Rules

### Tickets
Work is tracked as GitHub issues, numbered in order.
* Every ticket is named `WM-XXX - <summary>`, e.g. `WM-005 - Create the account and log in`.
* A pull request closes its ticket, with `Closes #<number>` in the description. If something small is left over, move it to the ticket where it belongs, so that finished work never stays open.
* `US-XXX` and `TS-XXX` tickets are from before the 1.0 rebuild and are all closed.

### Branches
* A pull request for a ticket uses the ticket code as its branch name, e.g. `WM-005`.
* Work with no ticket uses a short descriptive name, e.g. `fix-dialog-scroll`.
* Never push to `master`. Every change goes through a pull request.

### Commits
* Commits for a ticket start with the ticket code: `WM-005 - Description here`.
* The body says why the change was made, when that isn't obvious.
* Stage files by name. Don't run `git add -A` without checking what it picks up.

### Pull Requests
Every pull request description uses these three sections:

```
# What was the issue
# What changed
# Solution Review
```

Solution Review says how to run the change and what to try. A visible change always has screenshots, at phone and desktop size, of every new or changed screen and of what happens when something goes wrong. They should be enough to judge a small change without running it. Attach them with `gh pr edit <number> --attach`, so they stay out of the repository.

* One pull request is one thing a person can pull and try, with its API, screen and tests together.
* Most are 300 to 800 lines, not counting generated files. Split anything above 1,000. Every line should earn its place.
* Only one open pull request at a time may change the database or the API, or one stack of them. In a stack the order is fixed, so they can't clash.
* At most 3 pull requests waiting for review at a time.
* Include tests that would catch a real break. [TESTING.md](TESTING.md) says which kind to write.
* Any change to a screen gets checked in a real browser, at desktop and phone size.
* Discuss larger features before building them.

### Merging
* Pull requests are merged with a merge commit. Squash and rebase merges are turned off.
* When one pull request depends on another, stack them with GitHub's stacked pull requests (`gh stack`). Merge from the bottom up. GitHub rebases the ones above after each merge, so their commits are signed by GitHub rather than by the author.

### Code
* Data in the database stays forever. The rebuild for 1.0 starts with a new database once, and after that migrations only add, and each migration pull request says what it does to existing data. Never overwrite an original image upload.
* No ticket codes in code comments. A comment explains something non-obvious, or it goes.
* Never name a Docker build arg `VERSION` or any other MSBuild property. It breaks restore without an error. Use a name like `APP_VERSION`.

### Validation
Bad data must never reach the database. Every rule is checked in up to three places:
* **Server:** checks everything and has the final say. Simple rules, such as required fields and maximum lengths, are written once on the request classes. Rules that need the database, such as "this category is yours", live only here.
* **App:** checks the simple rules before sending. These checks are generated from the server's API description, never written by hand. Forms use them through `useForm`.
* **Database:** required columns, foreign keys, and unique and check constraints.

The generated checks support `[Required]`, `[MinLength]`, `[MaxLength]`, `[EmailAddress]`, `[Range]` with whole numbers, `[RegularExpression]` and enums. Any other rule makes a test fail. To add one, extend `InputRules.cs`, and add it to the example and cases in `WardrobeManager.Api.Tests/Rules/`, which both sides are tested with.

A change to several rows happens in one transaction. An upload is opened as an image before it is accepted, whatever its file name says.

### API versions
People update the app and their server at different times, so an older app has to keep working. The server knows its `Current` API version and the `OldestSupported` one.
* Adding something raises `Current`. Breaking something raises `OldestSupported` too.
* Never change what an existing field means. Add a new field instead.
* When unsure whether a change breaks an older app, raise `OldestSupported`.
* The version is a number the app sends with each request. It isn't part of the address, so routes look like `/api/items`, not `/api/v1/items`.
* The app's types and version number are generated from the server, never edited by hand.

After changing the API:
1. Raise the version in `backend/WardrobeManager.Api/Infrastructure/ApiVersion.cs`.
2. Run `npm run api` in `frontend`. It updates `backend/api.json` and the app's types.

CI compares `backend/api.json` with `master`, and fails if the version wasn't raised. It can't see a change in meaning, so that stays up to you.

### Screens
Every screen behind the login uses `Screen`, and the parts in `src/ui/states.tsx`:
* **Loading:** boxes where the content will appear, only when it takes a moment.
* **Empty:** a line drawing, what's missing, and a button for the next step.
* **Something failed:** what was already loaded stays, with a bar on top to try again. If nothing was loaded yet, the message fills the page.

Colours come from `src/ui/colours.ts`. A test checks that text and field borders have enough contrast, in light and dark mode.

### Code that runs on a phone
The app runs on three JavaScript engines: a browser, Node for the tests, and Hermes on Android. Hermes misses newer functions, and no test on a computer notices. `tsconfig.json` only allows functions up to ES2022, so using a newer one fails the type check. Don't raise that without checking Hermes.

A phone-sized browser window isn't a phone either. Try the keyboard, swiping, the camera and working offline on a real one.

### App packages
Add packages to the app with `npx expo install <name>`, not `npm install`. It picks the version that fits our Expo version. `react-native-reanimated`, `react-native-worklets` and `react-native-gesture-handler` are only listed to keep those versions: Expo Router brings them in, and npm would pick ones that don't build.

## Repo Layout
* `backend/`: the server and its tests. Each feature gets a folder in `Features/`, with one file per action.
* `frontend/`: the Expo app, for phones and the website. Screens are in `src/app/`.
* `docker/`: builds the server and the website into one image.
* `e2e/`: browser tests that run against that image.
* `docs/`: these documents.

## How To Run The Project Locally
You need the .NET 11 SDK and Node 24.

1. Clone the repository with `git clone https://github.com/m-GDEV/WardrobeManager`
2. Start the server: in `backend`, run `dotnet watch --project WardrobeManager.Api`
3. Start the website: in `frontend`, run `npm install` once, then `npm run web`
4. Go to `http://localhost:8081`

The server keeps its data in `backend/WardrobeManager.Api/data`. Delete that folder to start over.

### On A Phone
The phone and the computer have to be on the same network.

1. Start the server with `dotnet run --project WardrobeManager.Api --urls http://0.0.0.0:5100`
2. In `frontend`, run `npm start`, and scan the code with the [Expo Go](https://expo.dev/go) app
3. Enter `http://<the computer's address>:5100` as the server address

### As One Docker Image
This is how people will run it: one container with the server and the website. You need Docker with its buildx plugin.

1. In the root of the repository, run `docker compose up --build --detach`
2. Go to `http://localhost:5200`

All data is in the `data` volume. To use a folder instead, replace `data:/data` in `compose.yaml` and run `sudo chown 1654 <folder>` first, because the server doesn't run as root.

To try a build next to a server you really use, give it another name and port. It gets its own volume, so it can't touch the real data:
```bash
WARDROBE_PORT=5201 docker compose --project-name wardrobe-test up --build --detach
```
Open it in a private window. Browsers share cookies between ports, so logging in would log you out of the other one. To remove the test build and its data, run `docker compose --project-name wardrobe-test down --volumes`. Without that name, the same command deletes your real data.

For https, put a proxy such as Caddy or nginx in front. The server believes `X-Forwarded-Proto` only from private networks.

### Forgotten Password
The login screen shows this command too. Run it in the folder with `compose.yaml`, while the server is running:
```bash
docker compose exec app reset-password
```
It shows the account's email and a new password, and logs out every device. Without Docker, run `dotnet run --project WardrobeManager.Api -- reset-password` in `backend`.

### Back Up And Restore
The data folder holds everything: the database, the photos and the keys for logins. Back up the whole folder, and keep a copy on another computer. "Export everything" in Settings is for reading your data elsewhere. It can't be restored.

With Docker, this writes it to one file. The server has to be stopped, so nothing changes halfway:
```bash
docker compose stop
docker compose run --rm -T --user root --entrypoint tar app cz -C /data . > wardrobe-backup.tar.gz
docker compose start
```

To restore it, first check that the file is intact. Then replace all data with it. **This deletes what's there now:**
```bash
gzip --test wardrobe-backup.tar.gz
docker compose stop
docker compose run --rm -T --user root --entrypoint bash app -c 'rm -rf /data/* && tar xz -C /data' < wardrobe-backup.tar.gz
docker compose up --detach
```

**Before an upgrade,** the server copies the database to `backups` in the data folder by itself, and keeps the last 5 copies. Without a good copy, it doesn't upgrade. These copies have no photos, because an upgrade never changes them, so they don't replace your own backup.

If an upgrade fails, the server stops, and its log names the copy to use. Go back to the version you had before, then put the copy back:
```bash
docker compose stop
docker compose run --rm --entrypoint bash app -c 'cp /data/backups/<name of the copy> /data/wardrobe.db && rm -f /data/wardrobe.db-wal /data/wardrobe.db-shm'
docker compose up --detach
```
Anything added after that copy was made is gone. A server refuses a database that a newer server has used, so going back always needs the copy.

### As An Installed App
Expo Go is enough for most changes. Some things need the real app, such as your own certificates, or closing the app during an upload.

1. On GitHub, go to Actions, "Build APK", "Run workflow", and pick a branch
2. When it's finished, open the run and download the APK at the bottom of the page
3. Open it on your phone. It installs over an older version signed with the same key

### Signing Key
Android only updates an app when the new version is signed with the same key. The key is stored in this repository's secrets, and the maintainer keeps a copy outside GitHub. `.github/scripts/create-signing-key.sh` created it, and never replaces an existing one. A fork without a key gets an app signed with Expo's public test key.

## How To Run Tests
* Server: `dotnet test` in `backend`
* App: `npm test`, `npm run types` and `npm run lint` in `frontend`
* Browser tests: build the image with `docker build -f docker/Dockerfile -t wardrobe-manager .`, then in `e2e`, run `npm install`, `npx playwright install chromium` and `npm test`

### Changing The Database
In `backend/WardrobeManager.Api`, run `dotnet tool restore` once, then `dotnet ef migrations add <Name> -o Data/Migrations`. `UpgradeTests.cs` upgrades a filled database, so add data there for the tables your migration changes.
