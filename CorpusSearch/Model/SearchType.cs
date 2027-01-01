namespace CorpusSearch.Model;

public enum SearchType
{
    Manx,
    English,

    /// <summary>Speech corpus only: machine translations, searched after <see cref="English"/></summary>
    MachineEnglish,

    /// <summary>The verse/chapter reference field: an internal side-query run
    /// alongside Manx searches, never user-selected directly</summary>
    Reference,
}