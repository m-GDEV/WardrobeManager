# Testing

A test is worth having when it would catch a real break. A test that only repeats the code, checks a constant, or confirms that one method calls another gets deleted.

These rules are for the code written for 1.0. The tests of the old code go away together with it.

## Unit tests

For methods with real logic, such as the outfit generator, date rules or the version check. No database and no web server.

## Integration tests

Most tests are this kind. They start the real API with a temporary SQLite file and call it over HTTP, the way the app does. Don't use Entity Framework's in-memory database, because it accepts things SQLite refuses.

Every endpoint has tests for:
* the normal case
* no login
* something that belongs to another user
* bad data, if it writes anything

Every migration has a test that upgrades a database with data in it, and checks that nothing is lost.

## Browser tests

One per feature, following the path a user takes, for example adding an item and finding it again. They never check single buttons or texts. They run against the finished Docker image.

## By hand

Things only a phone can show, such as swiping, the camera, and closing the app during an upload. The pull request says what to try.
