using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using FTKCoopTempo;

internal static partial class Simulation
{
    private static TempoPanel Panel(Machine m)
    {
        FieldInfo f = typeof(Plugin).GetField("panel", BindingFlags.Instance | BindingFlags.NonPublic);
        return (TempoPanel)f.GetValue(m.plugin);
    }

    // 在固定画幅内把逻辑坐标映射到画面，直接驱动插件 OnGUI。
    private static void Mouse(Machine m, EventType e, float x, float y)
    {
        Event.current = new Event { type=e, button=0, mousePosition=new Vector2(263+x,129+y) };
        m.Call("OnGUI");
    }
    private static void Click(Machine m, float x, float y)
    {
        Mouse(m,EventType.MouseDown,x,y);
        Mouse(m,EventType.MouseUp,x,y);
    }
    private static void Preview(Machine m, string name)
    {
        GUI.BeginPreview(1150,910);
        m.Call("OnGUI");
        GUI.EndPreview(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
    }

    private static void CheckPanel()
    {
        PhotonNetwork.inRoom=true;
        PhotonNetwork.offlineMode=false;
        GameLogic.Instance.m_GameMode=GameLogic.GameMode.Multiplayer;
        EncounterSession.Instance.m_IsInCombat=false;
        host=0;
        clock=100000;
        pc = new Machine[] { new Machine(0), new Machine(1), new Machine(2) };
        Machine a=pc[0], b=pc[1];
        Run(18);
        Run(1,0,KeyCode.F6);
        Preview(a,"Host");
        Check(Panel(a).Visible && FTKInput.PreventClickSkip, "F6 opens guarded panel");
        int sent = PhotonPlayer.Sends;
        Check(!Panel(a).English && Panel(a).StateText("LINKED")=="已同步","Chinese is default");
        Run(1,0,KeyCode.F5);
        Preview(a,"HostEN");
        Check(Panel(a).English && Panel(a).Visible && !Panel(b).English &&
            a.Config<string>("Language").Value=="en" && PhotonPlayer.Sends==sent,
            "F5 affects only the local UI and sends no settings");
        Click(a,490,33);
        Run(1);
        Check(!Panel(a).English && Panel(a).Visible && a.Config<string>("Language").Value=="zh",
            "language button switches back without closing");
        long original=Panel(a).Draft.Code;
        Mouse(a,EventType.MouseDown,304,177);
        Mouse(a,EventType.MouseDrag,420,177);
        Mouse(a,EventType.MouseUp,428,177);
        Check(Panel(a).Draft.Travel==2 && Panel(a).Draft.Boat==1.5f, "drag changes only the selected slider");
        Click(a,465,177);
        Check(Panel(a).Draft.Speed(0)==1.95f,"minus button changes speed by 0.05");
        Click(a,583,219);
        Check(Panel(a).Draft.Boat==1.55f,"plus button changes boat independently");
        long unsaved=Panel(a).Draft.Code;
        Run(1,0,KeyCode.F5);
        Check(Panel(a).Draft.Code==unsaved && Panel(a).English,"language change preserves unsaved slider edits");
        Run(1,0,KeyCode.F5);
        Run(4);
        Check(PhotonPlayer.Sends==sent && At(6),"dragging drafts sends no updates");
        Click(a,330,609);
        Check(Panel(a).Draft.Code==original,"undo restores initial draft");
        Click(a,581,177);
        Click(a,581,303);
        Click(a,581,425);
        Click(a,465,467);
        Click(a,465,509);
        Tempo desired=Panel(a).Draft;
        Check(desired.Code>int.MaxValue && Tempo.IsValid(desired.Code) &&
            Tempo.Decode(desired.Code).Serialize()==desired.Serialize(),"48-bit profile round trip");
        Check(!Tempo.IsValid(0) && !Tempo.IsValid(22) && !Tempo.IsValid(long.MaxValue),"out-of-range fields rejected");
        Preview(a,"Custom");
        Click(a,520,608);
        Run(1);
        Check(!Panel(a).Visible && !FTKInput.PreventClickSkip && At(6),"apply releases input and awaits handshake");
        Run(16);
        Check(At(6.2f) && pc[2].flow.m_BoatMoveSpeed==6 && pc[2].fx.FocusAnimTime==.5f/1.55f &&
            pc[2].fx.m_EncounterSlotDelaySpeed==.5f/2.05f && pc[2].fx.m_ActionSlotDisplayTimeout==3f/1.95f,
            "independent slider values distributed to all peers");
        Check(a.Config<bool>("UseCustom").Value && Tempo.Parse(a.Config<string>("Values").Value,new Tempo()).Code==desired.Code,
            "custom settings persist as readable values");
        Run(1,1,KeyCode.F6);
        Preview(b,"Client");
        int beforeLang = PhotonPlayer.Sends;
        Click(b,495,29);
        Run(1);
        Preview(b,"ClientEN");
        Check(Panel(b).English && !Panel(a).English && Panel(b).StateText("LINKED")=="Synced" &&
            beforeLang==PhotonPlayer.Sends,"guest can change language while staying read-only");
        b.Call("Awake");
        Check(Panel(b).English && b.Config<string>("Language").Value=="en","saved language is restored at startup");
        sent=PhotonPlayer.Sends;
        Click(b,425,177);
        Run(1);
        Check(Panel(b).Draft.Code==desired.Code && PhotonPlayer.Sends==sent,"guest sees synchronized profile but cannot change it");
        Run(1,1,KeyCode.F6);
        Run(15,0,KeyCode.F8);
        Check(At(7),"preset after custom");
        Run(1,0,KeyCode.F6);
        Click(a,511,96);
        Check(Panel(a).Draft.Code==desired.Code, "saved custom survives preset switch");
        Mouse(a,EventType.MouseDown,130,30);
        Mouse(a,EventType.MouseDrag,170,40);
        Mouse(a,EventType.MouseUp,170,40);
        Click(a,583+40,177+10);
        Check(Panel(a).Draft.Travel==1.6f,"dragged window tracks new button hitboxes");
        Run(1,0,KeyCode.F6);
        Check(At(7),"F6 cancels unapplied edits");

        // 房间只剩一个真实玩家时必须手动勾选。新队友进入即重新握手。
        pc = new Machine[] { new Machine(0), new Machine(1), new Machine(2) };
        a=pc[0];
        PhotonPlayer[] trio=a.peers;
        a.peers=new PhotonPlayer[] { trio[0] };
        a.Step(clock,0);
        Check(a.flow.m_MoveSpeed==4 && a.plugin.Logger.Last.Contains("WAIT PLAYERS"),"solo online defaults to vanilla");
        sent=PhotonPlayer.Sends;
        a.Step(clock+100,0,KeyCode.F6);
        Preview(a,"Solo");
        Click(a,113,609);
        Preview(a,"SoloEnabled");
        a.Step(clock+150,0,KeyCode.F5);
        Preview(a,"SoloEnabledEN");
        Check(Panel(a).Solo && Panel(a).English,"solo test selection survives F5");
        Click(a,514,609);
        a.Step(clock+200,0);
        Check(a.flow.m_MoveSpeed==6 && a.plugin.Logger.Last.Contains("SOLO TEST") && sent==PhotonPlayer.Sends,
            "solo test is local and sends no settings");
        clock+=300;
        a.peers=trio;
        Run(1);
        Check(At(4),"new arrivals revoke solo immediately");
        Run(17);
        Check(At(6),"group returns to synchronized profile");
        a.peers=new PhotonPlayer[] {trio[0]};
        a.Step(clock,0);
        Check(a.flow.m_MoveSpeed==4,"solo permission is not sticky");
        a.Step(clock+100,0,KeyCode.F6);
        a.Call("OnDisable");
        Check(!FTKInput.PreventClickSkip && !Panel(a).Visible,"disabling the plugin releases input");
        GameLogic.Instance.m_GameMode=GameLogic.GameMode.SinglePlayer;
        Machine local=new Machine(0);
        local.Config<bool>("Hotkeys").Value=false;
        local.Step(clock+200,0,KeyCode.F5);
        Check(Panel(local).English && !Panel(local).Visible && local.plugin.Logger.Last.Contains("Standard"),
            "F5 also works without the panel and when speed shortcuts are disabled");
    }
}
