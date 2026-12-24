# Expo test

Throwaway code to decide between Expo and Flutter. It never gets merged, and the real app starts from scratch.

## Run it

You need the .NET 11 SDK and Node 22.13 or newer.

```bash
cd spike/app && npm ci && npx expo export -p web
cd ../server && ASPNETCORE_URLS=http://0.0.0.0:5080 dotnet run
```

* **Website:** open `http://localhost:5080`.
* **Phone:** install the APK from the latest "Expo test APK" run on GitHub, then enter `http://<computer's address>:5080`.
* **Password:** in `server/appsettings.json`. Photos are stored in `server/data`.

Only run it on your home network. This server is not built to be reachable from the internet.

## What to try on the phone

Use 10 to 20 photos of your own clothes.

1. **Upload:** pick about 20 photos. Force-stop the app halfway, then reopen it. The rest should continue without picking them again, and nothing should be added twice.
2. **Closet:** scroll fast through the grid. Does it stutter?
3. **Outfit:** swipe the rows. Does it feel good, and would you pick an outfit from this screen?
4. **Expired login:** a login runs out after 2 minutes here. Wait 3 minutes, then scroll and upload. You shouldn't notice anything.
5. **Offline:** tap "Save for offline", turn on airplane mode, force-stop and reopen. The closet should still show.
6. **Dark mode:** switch the phone to dark and back.

## What to try on a computer

1. Drop photos onto the page.
2. Use the outfit rows with the mouse arrows.
3. Make the window narrow and wide.

## Choose Flutter if

* swiping or scrolling stutters,
* picking or uploading photos is unreliable, or
* the desktop layout has to be fought for.
