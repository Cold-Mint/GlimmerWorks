namespace GlimmerWorks.Core.Saves;

public class SaveManager
{
    private readonly Dictionary<string, Saves> _savesDictionary = new();

    public int Count => _savesDictionary.Count;

    /// <summary>
    /// <para>Saves</para>
    /// <para>创建存档</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="saveManifest"></param>
    /// <returns></returns>
    public Saves CreateSaves(AppContext appContext, SaveManifest saveManifest)
    {
        var saves = new Saves(appContext, saveManifest);
        _savesDictionary[saveManifest.UUID] = saves;
        return saves;
    }

    /// <summary>
    /// <para>Save</para>
    /// <para>保存存档</para>
    /// </summary>
    /// <param name="uuid"></param>
    /// <returns></returns>
    public bool Save(string uuid)
    {
        return _savesDictionary.TryGetValue(uuid, out var saves) && saves.Save();
    }
}