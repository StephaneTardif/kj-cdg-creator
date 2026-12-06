namespace KJCDGCreator.Editor.Services;

public interface IProjectFileDialogService
{
    Task<string?> OpenProjectPathAsync();

    Task<string?> OpenSourceMp3PathAsync(string? currentPath);

    Task<string?> SaveProjectPathAsync(string? currentPath, string suggestedFileName);
}
