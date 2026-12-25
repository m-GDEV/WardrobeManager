using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Backgrounds;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Photos;

public record UploadedPhoto(Guid ItemId, Guid PhotoId);

/// <summary>
/// Adds an item from one photo, or adds the photo to an item that already exists. The app chooses the upload's id, so it can safely send the same upload again
/// when it didn't get an answer. The exact same photo is refused, unless the app allows it.
/// </summary>
public static class UploadPhoto
{
    public const int MaxBytes = 50_000_000;

    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/uploads/{uploadId:guid}", Handle)
        .Accepts<Stream>("application/octet-stream", "image/*")
        .WithMetadata(new RequestSizeLimitAttribute(MaxBytes))
        .Produces<UploadedPhoto>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    private static async Task<IResult> Handle(
        Guid uploadId, Guid? itemId, bool? allowDuplicate, bool? removeBackground, bool? isConsidering, HttpRequest request,
        ClaimsPrincipal login, AppDb db, PhotoStore store, PhotoReader reader, BackgroundRemover remover, TimeProvider time, CancellationToken stop)
    {
        var userId = login.GetUserId();
        if (await FindAsync(db, userId, uploadId) is { } earlier)
        {
            // Some clients only read the answer after sending everything.
            await request.Body.CopyToAsync(Stream.Null, stop);
            return Results.Ok(earlier);
        }

        var files = store.StartNew();
        try
        {
            var hash = await SaveOriginalAsync(request.Body, files.Original, stop);
            var details = await reader.ReadAsync(files, stop);

            // SQLite lets one transaction write at a time, so the same upload arriving twice waits here and finds the first.
            await using var transaction = await db.Database.BeginTransactionAsync(stop);
            if (await FindAsync(db, userId, uploadId) is { } justNow) return Results.Ok(justNow);

            if (allowDuplicate != true && await db.ItemPhotos.AnyAsync(p => p.UserId == userId && p.FileHash == hash
                && db.Items.Any(i => i.Id == p.ItemId && i.DeletedAt == null), stop))
                return Results.Problem("This photo is already in your closet.", statusCode: StatusCodes.Status409Conflict);

            Item? item = null;
            var sortOrder = 0;
            if (itemId is not null)
            {
                item = await db.Items.SingleOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, stop);
                if (item is null) return Results.Problem("The item for this photo doesn't exist any more.", statusCode: StatusCodes.Status404NotFound);

                var photos = db.ItemPhotos.Where(p => p.ItemId == itemId);
                if (await photos.CountAsync(stop) >= Item.MaxPhotos)
                    return Results.Problem($"An item can have {Item.MaxPhotos} photos at most.", statusCode: StatusCodes.Status400BadRequest);
                sortOrder = await photos.MaxAsync(p => (int?)p.SortOrder, stop) + 1 ?? 0;
            }

            var now = time.GetUtcNow().UtcDateTime;
            if (item is null)
            {
                db.Items.Add(item = new Item
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    CreatedAt = now,
                    Ownership = isConsidering == true ? OwnershipStatus.Considering : OwnershipStatus.Owned,
                });
            }
            var photo = new ItemPhoto
            {
                Id = Guid.NewGuid(),
                ItemId = item.Id,
                UserId = userId,
                SortOrder = sortOrder,
                UploadId = uploadId,
                FileHash = hash,
                Format = details.Format,
                Width = details.Width,
                Height = details.Height,
                CreatedAt = now,
                Background = removeBackground == true ? BackgroundRemovalStatus.Pending : BackgroundRemovalStatus.NotRequested,
            };
            db.ItemPhotos.Add(photo);
            await db.SaveChangesAsync(stop);

            // From here on the files are in their final place, so they go again if the database can't finish.
            files = store.Keep(files, photo.Id);
            await transaction.CommitAsync(CancellationToken.None);
            files = null;
            if (removeBackground == true) remover.Wake();
            return Results.Ok(new UploadedPhoto(item.Id, photo.Id));
        }
        catch (NotAPhotoException problem)
        {
            return Results.Problem(problem.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        // Usually the web server notices this before we do, and throws the same.
        catch (BadHttpRequestException problem) when (problem.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Results.Problem($"This file is too large. The most is {MaxBytes / 1_000_000} MB.", statusCode: problem.StatusCode);
        }
        finally
        {
            files?.Delete();
        }
    }

    private static Task<UploadedPhoto?> FindAsync(AppDb db, Guid userId, Guid uploadId) => db.ItemPhotos
        .Where(p => p.UserId == userId && p.UploadId == uploadId)
        .Select(p => new UploadedPhoto(p.ItemId, p.Id))
        .SingleOrDefaultAsync();

    /// <summary>Returns the file's hash.</summary>
    private static async Task<string> SaveOriginalAsync(Stream body, string path, CancellationToken stop)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        var buffer = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(buffer, stop)) > 0)
        {
            if (file.Length + read > MaxBytes) throw new BadHttpRequestException("Too large", StatusCodes.Status413PayloadTooLarge);
            hash.AppendData(buffer, 0, read);
            await file.WriteAsync(buffer.AsMemory(0, read), stop);
        }

        // The app deletes its copy once we answer, so the photo has to be on the disk by then.
        file.Flush(flushToDisk: true);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
