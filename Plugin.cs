using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

[assembly: AssemblyTitle("FTK Coop Tempo")]
[assembly: AssemblyVersion("1.2.0.0")]

namespace FTKCoopTempo
{
    [BepInPlugin("local.ftk.cooptempo", "FTK Coop Tempo", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> master, online, offline, keys, useCustom;
        private ConfigEntry<int> level;
        private ConfigEntry<string> values, language;
        private Tempo saved;
        private readonly SceneTimings timings = new SceneTimings();
        private readonly AttackWindow pulse = new AttackWindow();
        private readonly PartySync party = new PartySync();
        private readonly TempoPanel panel = new TempoPanel();
        private readonly InputGuard guard = new InputGuard();
        private GameFlow bound;
        private Room testRoom;
        private string shownState, shownRole, message;
        private long shownCode = -1;
        private float hideAt;
        private bool failed, guiFailed;

        // 读取本插件的本机偏好，初始化语言和八项可编辑设置。
        private void Awake()
        {
            language = Config.Bind("Panel","Language","zh","F5 switches the mod language. 插件语言 zh / en。");
            panel.English = string.Equals(language.Value,"en",StringComparison.OrdinalIgnoreCase);
            master = Config.Bind("General","Enabled",true,"Host or local switch (F9). 本地或房主开关，客机跟随房主。");
            online = Config.Bind("General","Online",true,"Join online sync. 关闭后无法完成全队确认。");
            offline = Config.Bind("General","Offline",true,"Enable in solo and local co-op. 单人和本地多人模式启用。");
            keys = Config.Bind("General","Hotkeys",true,"Enable F7–F9. F5/F6 remain available. 启用 F7 至 F9，F5 和 F6 仍可用。");
            level = Config.Bind("Speed","Level",2,"Preset 1–3. 常用档位 1 至 3。");
            level.Value = Math.Max(1,Math.Min(3,level.Value));
            bool travel = Config.Bind("Speed","Travel",true,"Use the F6 panel to adjust. 请在 F6 面板调整。").Value;
            bool dice = Config.Bind("Speed","Dice",true,"Use the F6 panel to adjust. 请在 F6 面板调整。").Value;
            bool attack = Config.Bind("Speed","Attack",true,"Use the F6 panel to adjust. 请在 F6 面板调整。").Value;
            Tempo initial = Tempo.Preset(level.Value);
            if (!travel) initial = initial.Set(0,0).Set(1,0);
            if (!dice) for (int i=2;i<=6;i++) initial=initial.Set(i,0);
            if (!attack) initial=initial.Set(7,0);
            useCustom = Config.Bind("Panel","UseCustom",!travel || !dice || !attack,"Use saved custom values. 启用我的设置。");
            values = Config.Bind("Panel","Values",initial.Serialize(),
                "Walk, vehicles, turn, Focus, rolls, events, results, attacks. 请在 F6 面板修改。");
            saved = Tempo.Parse(values.Value,initial);
            Logger.LogInfo("FTK Coop Tempo 1.2.0 loaded. F5 language, F6 panel, host sync protocol 110.");
        }

        private Tempo Current() { return useCustom.Value ? saved : Tempo.Preset(level.Value); }

        // 一次提交只写一遍配置。快捷预设不会覆盖上一次手调保存的八项倍率。
        private void Commit(bool one)
        {
            bool auto = Config.SaveOnConfigSet;
            try
            {
                Config.SaveOnConfigSet = false;
                useCustom.Value = panel.Choice == 0;
                if (useCustom.Value)
                {
                    saved = panel.Draft;
                    values.Value = saved.Serialize();
                }
                else level.Value = panel.Choice;
                master.Value = true;
                testRoom = one && panel.Solo ? PhotonNetwork.room : null;
            }
            finally { Config.SaveOnConfigSet = auto; }
            Config.Save();
        }

        private bool Keys(bool control, bool one)
        {
            // 客机也可以立即切换语言。保留未应用的滑条草稿和房主同步状态。
            if (panel.Pending == PanelCommand.Language || Input.GetKeyDown(KeyCode.F5))
            {
                panel.Pending = PanelCommand.None;
                panel.English = !panel.English;
                language.Value = panel.English ? "en" : "zh";
                if (!Config.SaveOnConfigSet) Config.Save();
                return true;
            }
            bool toggle = keys.Value && Input.GetKeyDown(KeyCode.F9);
            bool down = keys.Value && Input.GetKeyDown(KeyCode.F7);
            bool up = keys.Value && Input.GetKeyDown(KeyCode.F8);
            if (panel.Pending != PanelCommand.None)
            {
                if (control)
                {
                    if (panel.Pending == PanelCommand.Apply) Commit(one);
                    else master.Value = !master.Value;
                }
                panel.Close();
                return true;
            }
            if (!toggle && !up && !down) return false;
            if (!control) return true;
            if (toggle)
            {
                panel.Close();
                master.Value = !master.Value;
            }
            else
            {
                int old = panel.Visible && panel.Choice > 0 ? panel.Choice : level.Value;
                int index = Math.Max(1,Math.Min(3,old + (up ? 1 : -1)));
                if (panel.Visible) panel.Pick(index);
                else { level.Value = index; useCustom.Value = false; }
            }
            return true;
        }

        private static int Which(Tempo current)
        {
            for (int i=1;i<=3;i++) if (Tempo.Preset(i).Code == current.Code) return i;
            return 0;
        }

        // 游戏画面显示中文状态；日志保留英文关键字，便于联机双方核对。
        private void ShowState(string role, string state, long code, bool force)
        {
            if (!force && role == shownRole && state == shownState && code == shownCode) return;
            shownRole = role;
            shownState = state;
            shownCode = code;
            int pick = Which(Tempo.Decode(code));
            string detail = code==0 ? panel.T("原速","Default") : pick==0 ? panel.T("自定义","Custom") :
                panel.T(pick==1 ? "轻快" : pick==2 ? "推荐" : "快速",TempoPanel.EnglishPresets[pick-1]);
            string who = role=="LOCAL" ? panel.T("本地","Local") : role=="HOST" ? panel.T("房主","Host") : panel.T("队友","Guest");
            message = who+" / "+panel.StateText(state)+" / "+detail+panel.T("     F5 English   F6 面板","     F5 中文   F6 Panel");
            hideAt = Time.realtimeSinceStartup + 3f;
            Logger.LogInfo("FTK   "+role+"   "+state+"   "+detail+"   "+Tempo.Decode(code).Serialize());
        }

        // 面板绘制出错时解除遮罩，避免 UI 异常把游戏输入锁住。
        private void OnGUI()
        {
            if (failed || guiFailed) return;
            try { panel.Draw(Time.realtimeSinceStartup < hideAt ? message : null); }
            catch (Exception error)
            {
                guiFailed = true;
                panel.Close();
                guard.Release();
                Logger.LogError(error);
            }
        }

        private void LateUpdate()
        {
            if (failed) return;
            try
            {
                uiStartGame start = uiStartGame.Instance;
                if (start == null || !start.m_GameStarted || !start.m_FahrulEntered)
                {
                    LeaveWorld();
                    return;
                }
                GameLogic logic = GameLogic.Instance;
                GameFlow flow = GameFlow.Instance;
                if (logic == null || logic.m_GameAborted || flow == null)
                {
                    LeaveWorld();
                    return;
                }
                bool multi = logic.m_GameMode == GameLogic.GameMode.Multiplayer;
                if (multi ? !online.Value : !offline.Value) { LeaveWorld(); return; }
                if (!ReferenceEquals(bound,flow))
                {
                    LeaveWorld();
                    bound = flow;
                }
                RunFrame(flow,multi);
            }
            catch (Exception error)
            {
                failed = true;
                Logger.LogError(error);
                LeaveWorld();
            }
        }

        private void RunFrame(GameFlow flow, bool multi)
        {
            bool control = !multi || (!PhotonNetwork.offlineMode && PhotonNetwork.inRoom &&
                PhotonNetwork.player != null && PhotonNetwork.masterClient != null &&
                PhotonNetwork.player.ID == PhotonNetwork.masterClient.ID && PhotonNetwork.isMasterClient);
            bool one = multi && control && PhotonNetwork.room != null && PhotonNetwork.playerList != null &&
                       PhotonNetwork.playerList.Length == 1;
            if (!one || !ReferenceEquals(testRoom, PhotonNetwork.room)) testRoom = null;

            // 试调许可不写入配置。只要同学加入或房间改变，立即取消并退回同步流程。
            string role = multi ? (control ? "HOST" : "CLIENT") : "LOCAL";
            if (panel.Visible && (role != shownRole || (multi && (party.Participants==1) != one)))
                panel.Close();
            bool pressed = Keys(control,one);
            long code = master.Value ? Current().Code : 0L;
            string state;
            if (multi)
            {
                code = party.Tick(code,testRoom != null);
                state = party.State;
            }
            else
            {
                party.Leave();
                state = code==0 ? "OFF" : "ON";
            }
            Tempo live = Tempo.Decode(code);
            Tempo selected = control ? Current() : live;
            int choice = control ? (useCustom.Value ? 0 : level.Value) : Which(live);
            panel.Refresh(role,state,control,one,master.Value,selected,saved,choice,testRoom != null);
            if (!guiFailed && Input.GetKeyDown(KeyCode.F6))
            {
                if (panel.Visible) panel.Close();
                else panel.Open(selected, choice, testRoom != null);
            }
            guard.Tick(panel.Visible);
            ShowState(role,state,code,pressed);
            if (code==0) { Restore(); return; }
            FTKUI ui = FTKUI.Instance;
            timings.Apply(flow, VisualParams.Instance, ui != null ? ui.m_MovementSlots : null, live);
            bool boost = live.Attack > 1f && flow.m_CanSpeedUp && IsAttackVisible();
            UpdateClock(boost,flow.CombatSpeedUpOn,live.Attack);
        }

        private static bool IsAttackVisible()
        {
            EncounterSession scene = EncounterSession.Instance;
            uiOptionsMenu menu = uiOptionsMenu.Instance;
            return scene != null && scene.m_IsInCombat && menu != null && !menu.IsPaused && !menu.m_Showing;
        }

        private void UpdateClock(bool active, bool skip, float speed)
        {
            float current = Time.timeScale;
            float next = pulse.Next(current,active,skip,speed,Time.realtimeSinceStartup);
            if (current != next) Time.timeScale = next;
        }

        private void Restore()
        {
            if (ReferenceEquals(bound,null)) return;
            UpdateClock(false,bound != null && bound.CombatSpeedUpOn,1f);
            timings.Clear();
        }

        private void LeaveWorld()
        {
            guard.Release();
            panel.Close();
            testRoom = null;
            Restore();
            bound = null;
            shownCode = -1;
            party.Leave();
        }

        private void OnDisable() { LeaveWorld(); }
        private void OnDestroy() { LeaveWorld(); guard.Dispose(); panel.Dispose(); }
    }
}
