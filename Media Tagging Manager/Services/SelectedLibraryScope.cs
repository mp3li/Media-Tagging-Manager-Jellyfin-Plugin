using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.MediaTaggingManager.Services;

/// <summary>Resolves selected virtual libraries independently of physical folder ancestry.</summary>
public static class SelectedLibraryScope
{
    /// <summary>Returns the first selected virtual library currently containing the item, or null.</summary>
    public static Guid? FindLibraryId(ILibraryManager libraryManager, BaseItem item, IEnumerable<Guid> selectedLibraryIds)
    {
        var selected = selectedLibraryIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (selected.Length == 0)
        {
            return null;
        }

        // GetTopParent identifies a physical scan root, which need not have the
        // CollectionFolder ID returned by GetVirtualFolders and saved in settings.
        var libraries = libraryManager.GetCollectionFolders(item).Select(folder => folder.Id).ToHashSet();
        return selected.Where(libraries.Contains).Select(id => (Guid?)id).FirstOrDefault();
    }
}
