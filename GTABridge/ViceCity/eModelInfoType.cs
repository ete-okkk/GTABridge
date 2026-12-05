namespace GTABridge.ViceCity
{
    /// <summary>
    /// Tipo de CBaseModelInfo (from plugin-sdk eModelInfoType, VC). Nativo: int8.
    /// </summary>
    public enum eModelInfoType
    {
        MODEL_INFO_INVALID = -1,
        MODEL_INFO_NONE = 0,
        MODEL_INFO_SIMPLE = 1,
        MODEL_INFO_TIME = 3,
        MODEL_INFO_WEAPON = 4,
        MODEL_INFO_CLUMP = 5,
        MODEL_INFO_VEHICLE = 6,
        MODEL_INFO_PED = 7
    }
}
