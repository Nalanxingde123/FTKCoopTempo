using System;
using System.Reflection;
using FTKCoopTempo;
using BepInEx.Configuration;
using UnityEngine;

// 三个独立的插件实例和属性缓存。每轮末才同步缓存，模拟发送与接收不在同一帧。
internal class Machine
{
    internal readonly Plugin plugin = new Plugin();
    internal readonly Room room = new Room();
    internal readonly GameFlow flow = new GameFlow();
    internal readonly VisualParams fx = new VisualParams();
    internal readonly FTKUI ui = new FTKUI();
    internal PhotonPlayer[] peers = { new PhotonPlayer { ID = 1 }, new PhotonPlayer { ID = 2 }, new PhotonPlayer { ID = 3 } };
    internal float scale = 1.1f;
    internal int id;
    internal Machine(int index)
    {
        id = index;
        peers[id].CustomProperties["other"] = 123;
        Call("Awake");
    }
    internal ConfigEntry<T> Config<T>(string name) { return (ConfigEntry<T>)plugin.Config.Values[name]; }
    internal void Call(string name)
    {
        typeof(Plugin).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
    }
    internal void Step(int ms, int host, KeyCode key = KeyCode.None)
    {
        PhotonNetwork.room = room;
        PhotonNetwork.playerList = peers;
        PhotonNetwork.player = peers[id];
        PhotonNetwork.masterClient = peers[host];
        PhotonNetwork.ServerTimestamp = ms;
        Time.realtimeSinceStartup = ms * .001f;
        Time.timeScale = scale;
        GameFlow.Instance = flow;
        FTKUI.Instance = ui;
        VisualParams.Instance = fx;
        Input.Key = key;
        Call("LateUpdate");
        scale = Time.timeScale;
    }
}

internal static partial class Simulation
{
    private static Machine[] pc;
    private static int host, clock, count;
    private static void Check(bool test, string name)
    {
        if (!test) throw new Exception("FAIL " + name);
        Console.WriteLine("PASS " + name);
        count++;
    }
    private static bool At(float v)
    {
        foreach (Machine m in pc) if (m.flow.m_MoveSpeed != v) return false;
        return true;
    }
    private static void Exchange()
    {
        foreach (Machine sender in pc)
        {
            var own = sender.peers[sender.id].CustomProperties;
            foreach (Machine receiver in pc)
            {
                if (sender == receiver) continue;
                var copy = receiver.peers[sender.id].CustomProperties;
                copy.Clear();
                foreach (var entry in own) copy.Add(entry.Key, entry.Value);
            }
        }
    }
    private static void Run(int rounds, int keyboard = -1, KeyCode key = KeyCode.None, int missing = -1)
    {
        for (int i = 0; i < rounds; i++)
        {
            for (int j = 0; j < 3; j++)
                if (j != missing) pc[j].Step(clock, host, i == 0 && keyboard == j ? key : KeyCode.None);
            Exchange();
            clock = unchecked(clock + 100);
        }
    }
    public static void Main()
    {
        PhotonNetwork.inRoom = true;
        pc = new Machine[] { new Machine(0), new Machine(1), new Machine(2) };
        pc[1].Config<int>("Level").Value = 1;
        pc[2].Config<bool>("Enabled").Value = false;
        pc[2].Config<bool>("Dice").Value = false;
        uiStartGame.Instance.m_FahrulEntered = false;
        Run(1);
        Check(At(4) && PhotonPlayer.Sends == 0, "no writes outside world");
        uiStartGame.Instance.m_FahrulEntered = true;
        Run(60, -1, KeyCode.None, 2);
        Check(At(4) && pc[0].plugin.Logger.Last.Contains("WAIT MOD"), "missing third player keeps vanilla");
        Run(2);
        Check(At(4), "no early activation during lead time");
        Run(58, -1, KeyCode.None, 2);
        Check(At(4) && pc[0].plugin.Logger.Last.Contains("WAIT MOD"), "final delivery missing keeps host and peers at vanilla");
        Run(11);
        Check(At(6) && pc[2].fx.m_SlotDelaySpeed == .2f, "late join and divergent local settings converge on host level 2");
        Check(pc[0].plugin.Logger.Last.Contains("HOST   LINKED") && pc[1].plugin.Logger.Last.Contains("CLIENT   LINKED"), "role indicators");
        Check(pc[1].flow.m_BoatMoveDecceleration == 2.25f && pc[0].ui.m_MovementSlots.m_TransitionTime == .5f, "boat acceleration and turn panel");
        Check(pc[2].fx.m_EncounterSlotFinishSpeed == .75f && Tempo.Shorten(0, 2, .1f) == 0, "dice result floor and original zero");
        int sends = PhotonPlayer.Sends;
        Run(30, 1, KeyCode.F8);
        Run(2, 2, KeyCode.F9);
        Check(At(6) && pc[1].Config<int>("Level").Value == 1 && !pc[2].Config<bool>("Enabled").Value &&
            sends == PhotonPlayer.Sends, "guest keys read only and steady state silent");
        Run(3, 0, KeyCode.F8);
        Check(At(6), "retain last confirmed level before cutover");
        Run(13);
        Check(At(7) && pc[2].fx.m_SlotDelaySpeed == .4f/2.5f, "level 3 on all peers without stacking");
        Run(1, 0, KeyCode.F7);
        Run(1, 0, KeyCode.F7);
        Run(16);
        Check(At(5), "rapid changes supersede stale acknowledgements");
        Run(2, 0, KeyCode.F9);
        Check(At(4) && pc[0].fx.m_SlotDelaySpeed == .4f, "host off reverts all peers");
        clock = int.MaxValue - 500;
        Run(18, 0, KeyCode.F9);
        Check(At(5), "shared server time crosses signed timestamp wrap");
        clock = 20000;
        host = 1;
        pc[1].Config<int>("Level").Value = 2;
        Run(1);
        Check(At(4), "new master invalidates prior session");
        Run(17);
        Check(At(6), "new master requires fresh approvals");
        foreach (Machine m in pc) m.peers[2].IsInactive = true;
        Run(2);
        Check(At(4), "inactive member suspends acceleration");
        foreach (Machine m in pc) m.peers[2].IsInactive = false;
        Run(16);
        Check(At(6), "inactive member resumes through new handshake");
        pc[0].Config<bool>("Online").Value = false;
        Run(60);
        Check(At(4), "opt out restores peers");
        pc[0].Config<bool>("Online").Value = true;
        Run(18);
        Check(At(6), "opt in resumes");
        GameLogic.Instance.m_GameAborted = true;
        Run(2);
        Check(At(4) && pc[1].peers[1].CustomProperties.Count == 1 &&
            (int)pc[1].peers[1].CustomProperties["other"] == 123, "disconnect cleanup preserves other keys");
        GameLogic.Instance.m_GameAborted = false;
        PhotonNetwork.inRoom = false;
        Run(3);
        Check(At(4), "no online acceleration when disconnected");
        PhotonNetwork.inRoom = true;
        pc[0].peers[1].CustomProperties[PartySync.Key] = "C" + new string('a', 32) + "/30/25000";
        pc[0].Step(clock, host);
        Check(pc[0].flow.m_MoveSpeed == 4, "stale commit without local approval ignored");
        pc[0].peers[1].CustomProperties[PartySync.Key] = "P" + new string('a', 32) + "/99";
        pc[0].Step(clock, host);
        Check(pc[0].flow.m_MoveSpeed == 4 && pc[0].plugin.Logger.Last.Contains("WAIT HOST"), "invalid level rejected");
        GameLogic.Instance.m_GameMode = GameLogic.GameMode.SinglePlayer;
        PhotonNetwork.offlineMode = true;
        Machine one = pc[1];
        one.Step(30000, host);
        Check(one.flow.m_MoveSpeed == 6 && one.scale == 1.1f, "local play does not change idle clock");
        EncounterSession.Instance.m_IsInCombat = true;
        one.flow.m_CanSpeedUp = true;
        one.Step(31000, host);
        Check(one.scale == 1.75f, "attack window");
        one.scale = 0;
        uiOptionsMenu.Instance.IsPaused = true;
        one.Step(32000, host);
        Check(one.scale == 0, "pause untouched");
        uiOptionsMenu.Instance.IsPaused = false;
        one.scale = 1.1f;
        one.Step(33000, host);
        one.flow.m_CanSpeedUp = false;
        one.Step(33100, host);
        Check(one.scale == 1.1f, "restore actual base after attack");
        one.flow.m_CanSpeedUp = true;
        one.Step(34000, host);
        one.scale = 2f;
        one.flow.CombatSpeedUpOn = true;
        one.Step(34100, host);
        Check(one.scale == 2f, "native fast-forward takes priority");
        one.flow.CombatSpeedUpOn = false;
        one.flow.m_CanSpeedUp = false;
        one.scale = 1.1f;
        one.Step(35000, host);
        one.flow.m_CanSpeedUp = true;
        one.Step(35100, host);
        one.Step(44000, host);
        one.Step(45000, host);
        Check(one.scale == 1.1f, "stuck attack expires and stays blocked");
        one.flow.m_CanSpeedUp = false;
        one.Step(45100, host);
        one.flow.m_CanSpeedUp = true;
        one.Step(45200, host);
        one.flow.m_MoveSpeedMin = 9;
        one.Step(45300, host, KeyCode.F9);
        Check(one.flow.m_MoveSpeedMin == 9 && one.flow.m_MoveSpeed == 4 && one.scale == 1.1f,
            "emergency off restores owned values only");
        CheckPanel();
        Console.WriteLine("PASS TOTAL " + count);
    }
}
