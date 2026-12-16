using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelsConfig", menuName = "Config/LevelsConfig")]
public class LevelsConfig : ScriptableObject
{
    public List<LevelEntry> m_Levels = new List<LevelEntry>();

    public LevelEntry GetLevel(int _Index)
    {
        if (m_Levels == null || m_Levels.Count == 0)
            return null;

        if (_Index < 0 || _Index >= m_Levels.Count)
            return m_Levels[0];

        return m_Levels[_Index];
    }
}

[Serializable]
public class LevelEntry
{
    public string m_Name;
    public List<PowerUpData> m_PowerUps = new List<PowerUpData>();
}
