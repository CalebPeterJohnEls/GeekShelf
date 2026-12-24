using System.ComponentModel.DataAnnotations;

namespace GeekShelf_API.Models;

// Names must match the Android enum
public enum MediaType { GAME, MOVIE, TV_SERIES, COMIC_BOOK, ANIME, MANGA }

public record ItemRequest(
    MediaType MediaType,
    [Required, StringLength(300)] string Title,
    [StringLength(100)] string? ExternalId,
    [StringLength(2000)] string? ImageUrl,
    [Range(0, 5)] int Rating,
    [StringLength(4000)] string? Comments,
    [RegularExpression("SHELF_TOP_ROOM1|SHELF_RIGHT_FACING|SHELF_RIGHT_ROOM2|SHELF_TOP_LEFT_ROOM2|SHELF_TOP_RIGHT_ROOM2")] string? ShelfId,
    [Range(0, 100000)] int ShelfPosition,
    [StringLength(50)] string? Status,
    [StringLength(500)] string? Genres,
    [Range(0, 100)] int? Progress,
    [StringLength(2000)] string? BackdropUrl = null);
