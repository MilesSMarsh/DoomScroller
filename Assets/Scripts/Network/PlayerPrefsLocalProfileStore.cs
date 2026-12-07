using UnityEngine;

namespace DoomScroller.Network
{
    // On WebGL, PlayerPrefs only reach browser storage (IndexedDB) once saved, so every
    // write calls PlayerPrefs.Save(). Keys are separate from the credential store's.
    public sealed class PlayerPrefsLocalProfileStore : ILocalProfileStore
    {
        const string JsonKey = "DoomScroller.LocalProfile.Json";
        const string RevisionKey = "DoomScroller.LocalProfile.Revision";

        public string Json => PlayerPrefs.HasKey(JsonKey) ? PlayerPrefs.GetString(JsonKey) : null;
        public int Revision => PlayerPrefs.GetInt(RevisionKey, 0);

        public void Write(string json, int revision)
        {
            PlayerPrefs.SetString(JsonKey, json);
            PlayerPrefs.SetInt(RevisionKey, revision);
            PlayerPrefs.Save();
        }
    }
}
