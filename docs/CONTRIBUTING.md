# Contributing

**Code contributions are paused until 1.0 is out**, because most of the current code is being replaced. Ideas and bug reports are very welcome: please [open an issue](https://github.com/m-GDEV/WardrobeManager/issues/new).

The rules below apply to everyone who works on the project, AI agents included. Contributions are accepted under the project's licence, AGPL 3.0.

## Workflow Rules

### Tickets
Work is tracked as GitHub issues, numbered in order.
* Every ticket is named `WM-XXX - <summary>`, e.g. `WM-005 - Create the account and log in`.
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

Solution Review says how to run the change and what to try. It has images or video of the before and after when the change is visible.

* One pull request is one thing a person can pull and try, with its API, screen and tests together.
* Most are 300 to 800 lines, not counting generated files. Split anything above 1,000. Every line should earn its place.
* Only one open pull request at a time may change the database or the API.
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
* **App:** checks the simple rules before sending. These checks are generated from the server's API description, never written by hand.
* **Database:** required columns, foreign keys, and unique and check constraints.

A change to several rows happens in one transaction. An upload is opened as an image before it is accepted, whatever its file name says.

### API versions
People update the app and their server at different times, so an older app has to keep working. The server knows its `Current` API version and the `OldestSupported` one.
* Adding something raises `Current`. Breaking something raises `OldestSupported` too.
* Never change what an existing field means. Add a new field instead.
* When unsure whether a change breaks an older app, raise `OldestSupported`.
* The version is a number the app sends with each request. It isn't part of the address, so routes look like `/items`, not `/v1/items`.
* The app's types and version number are generated from the server, never edited by hand.

## How To Setup The Development Environment
1. Install `.NET 11 SDK` for your platform
2. Install `Node` and `npm` and make sure that they are in your PATH
3. Install `docker`

## How To Run The Project Locally
1. Clone the repository with `git clone https://github.com/m-GDEV/WardrobeManager` and run `cd ./WardrobeManager`
2. Open two terminals
  * In one, run `cd ./WardrobeManager.Presentation` and `dotnet watch -lp https`
  * In the other, run `cd ./WardrobeManager.Api` and `dotnet watch -lp https`
3. Go to `https://localhost:7026` and see the backend running
4. Go to `https://localhost:7147` and see the frontend running

## How To Run Tests
Run `dotnet test` in the main folder.
