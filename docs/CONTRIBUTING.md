# Contributing Document

Contributions are what make the open source community such an amazing place to learn, inspire, and create. Any contributions you make are **greatly appreciated**.
 
If you have a suggestion that would make this better, please fork the repo and create a pull request. You can also simply open an issue with the tag "enhancement".

 Don't forget to give the project a star! Thanks again!
 1. Fork the Project on Github
 2. Create your Feature Branch named after its ticket (`git checkout -b TS-030`)
 3. Commit your Changes (`git commit -m 'TS-030 - Return a DTO from GET /user'`)
 4. Push to the Branch (`git push origin TS-030`)
 5. Open a Pull Request on Github

## Workflow Rules

### Tickets
Work is tracked as GitHub issues, numbered in order.
* User stories: `US-XXX - <summary>`, e.g. `US-014 - Filter by Season`
* Tasks: `TS-XXX - <summary>`, e.g. `TS-030 - Fix API security issues`

### Branches
* A pull request for a ticket uses the ticket code as its branch name, e.g. `TS-030`.
* Work with no ticket uses a short descriptive name, e.g. `fix-dialog-scroll`.
* Never push to `master`. Every change goes through a pull request.

### Commits
* Commits for a ticket start with the ticket code: `TS-003 - Description here`.
* The body says why the change was made, when that isn't obvious.
* Stage files by name. Don't run `git add -A` without checking what it picks up.

### Pull Requests
Every pull request description uses these three sections:

```
# What was the issue
# What changed
# Solution Review
```

Solution Review holds images or video of the before and after, when the change is visible. For changes with nothing to show, describe how it was tested.

* Keep pull requests small. Every line should earn its place.
* At most 3 pull requests waiting for review at a time.
* Include tests that would catch a real break. No tests for migrations.
* Any change to Razor markup gets checked in a real browser, at desktop and phone size. ViewModel tests don't prove the page renders.
* Discuss larger features before building them.

### Merging
* Pull requests are merged with a merge commit. Squash and rebase merges are turned off.
* When one pull request depends on another, stack them with GitHub's stacked pull requests (`gh stack`). Merge from the bottom up. GitHub rebases the ones above after each merge, so their commits are signed by GitHub rather than by the author.

### Code
* Data in the database stays forever. Migrations only add, and each migration pull request says what it does to existing data. Never overwrite an original image upload.
* API routes stay as they are, e.g. `/clothing`, not `/api/v1/clothing`.
* No ticket codes in code comments. A comment explains something non-obvious, or it goes.
* Don't nest a library `<Dialog>` inside another one. It opens inside the parent instead of on the screen.
* Never name a Docker build arg `VERSION` or any other MSBuild property. It breaks restore without an error. Use a name like `APP_VERSION`.

## How To Setup The Development Environment
1. Install `.NET 11 SDK` for your platform
2. Install `Node` and `npm` and make sure that they are in your PATH
4. Install `docker`

## How To Run The Project Locally
1. Clone the repository with `git clone https://github.com/m-GDEV/WardrobeManager` and run `cd ./WardrobeManager`
2. Open two terminals
  * In one, run `cd ./WardrobeManager.Presentation` and `dotnet watch -lp https`
  * In the other, run `cd ./WardrobeManager.Api` and `dotnet watch -lp https`
3. Go to `https://localhost:7026` and see the backend running
3. Go to `https://localhost:7147` and see the frontend running

## How To Run Tests
TODO: actually make tests before you fill this out lol
