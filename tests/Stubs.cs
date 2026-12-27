// 离线测试用的最小 API。发布用 build.ps1 不会引用这里的代码。
using System;
using System.Collections.Generic;
using Props = ExitGames.Client.Photon.Hashtable;

namespace ExitGames.Client.Photon
{
    public class Hashtable : Dictionary<object, object> { }
}
public class Room { }
public class PhotonPlayer
{
    public int ID;
    public bool IsInactive;
    public Props CustomProperties = new Props();
    public static int Sends;
    public void SetCustomProperties(Props changes)
    {
        if (!ReferenceEquals(this, PhotonNetwork.player) || changes.Count != 1 ||
            !changes.ContainsKey(FTKCoopTempo.PartySync.Key)) throw new Exception("Unexpected write");
        Sends++;
        foreach (var kv in changes)
        {
            if (kv.Value == null) CustomProperties.Remove(kv.Key);
            else CustomProperties[kv.Key] = kv.Value;
        }
    }
}
public static class PhotonNetwork
{
    public static Room room;
    public static PhotonPlayer[] playerList;
    public static PhotonPlayer player, masterClient;
    public static bool offlineMode, inRoom;
    public static bool isMasterClient { get { return player == masterClient; } }
    public static int ServerTimestamp;
}

namespace UnityEngine
{
    public class Object
    {
        public static void DontDestroyOnLoad(Object obj) {}
        public static void Destroy(Object obj)
        {
            GameObject go = obj as GameObject;
            if (go != null) go.SetActive(false);
        }
    }
    public enum KeyCode { None, F5, F6, F7, F8, F9 }
    public static class Input
    {
        public static KeyCode Key;
        public static bool[] MouseButtons = new bool[3];
        public static bool GetMouseButton(int button)
        {
            return button >= 0 && button < MouseButtons.Length && MouseButtons[button];
        }
        public static bool GetKeyDown(KeyCode code) { return Key == code; }
    }
    public static class Time { public static float realtimeSinceStartup, timeScale = 1; }
    public static class Screen { public static int width = 1920, height = 1080; }
}

namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; }
    public class ConfigFile
    {
        public bool SaveOnConfigSet = true;
        public int SaveCount;
        public void Save() { SaveCount++; }
        public Dictionary<string, object> Values = new Dictionary<string, object>();
        public ConfigEntry<T> Bind<T>(string section, string key, T value, string hint)
        {
            if (Values.ContainsKey(key)) return (ConfigEntry<T>)Values[key];
            ConfigEntry<T> item = new ConfigEntry<T> { Value = value };
            Values[key] = item;
            return item;
        }
    }
}
namespace BepInEx
{
    public class BepInPlugin : Attribute { public BepInPlugin(string id, string name, string v) {} }
    public class Log
    {
        public string Last;
        public void LogInfo(string s) { Last = s; }
        public void LogError(Exception ex) { throw new Exception("Plugin failed", ex); }
    }
    public class BaseUnityPlugin
    {
        public Configuration.ConfigFile Config = new Configuration.ConfigFile();
        public Log Logger = new Log();
    }
}

// 与原版属性名保持一致，便于验证 InputGuard 对跳过开关的读取和恢复。
public class FTKInput
{
    public static FTKInput Instance = new FTKInput();
    private static bool m_PreventClickSkip { get; set; }
    public static bool PreventClickSkip { get { return m_PreventClickSkip; } }
    public static void SetPreventClickSkip(bool flag) { m_PreventClickSkip = flag; }
    public int ResetCount;
    public void ResetLeftClick() { ResetCount++; }
}

public class GameFlow : UnityEngine.Object
{
    public static GameFlow Instance;
    public float m_MoveSpeed = 4, m_MoveSpeedMin = 1, m_MoveSneakSpeed = 3;
    public float m_MoveAcceleration = 0.2f, m_MoveDecceleration = 1;
    public float m_BoatMoveSpeed = 4, m_BoatMoveSpeedMin = 1;
    public float m_BoatMoveAcceleration = 0.2f, m_BoatMoveDecceleration = 1;
    public bool m_CanSpeedUp, CombatSpeedUpOn;
}
public class VisualParams : UnityEngine.Object
{
    public static VisualParams Instance;
    public float FocusAnimTime = .5f;
    public float m_SlotDelaySpeed = .4f, m_EncounterSlotDelaySpeed = .5f, m_SlotEachAnimTime = .5f;
    public float m_SlotFinishSpeed = 1, m_SlotFinishSpeedCombat = 1.5f;
    public float m_EncounterSlotFinishSpeed = 1, m_ActionSlotDisplayTimeout = 3;
}
public class uiMovementSlots : UnityEngine.Object
{
    public float m_TransitionTime = 1, m_SlotAppearDelay = .8f, m_FadeOutTime = 2;
}
public class FTKUI
{
    public static FTKUI Instance;
    public uiMovementSlots m_MovementSlots = new uiMovementSlots();
}
public class uiStartGame
{
    public static uiStartGame Instance = new uiStartGame();
    public bool m_GameStarted = true, m_FahrulEntered = true;
}
public class GameLogic
{
    public enum GameMode { SinglePlayer, Multiplayer, LocalMultiplayer }
    public static GameLogic Instance = new GameLogic();
    public bool m_GameAborted;
    public GameMode m_GameMode = GameMode.Multiplayer;
}
public class uiOptionsMenu
{
    public static uiOptionsMenu Instance = new uiOptionsMenu();
    public bool IsPaused, m_Showing;
}
public class EncounterSession
{
    public static EncounterSession Instance = new EncounterSession();
    public bool m_IsInCombat;
}
