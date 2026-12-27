using System;
using System.Globalization;
using UnityEngine;

namespace FTKCoopTempo
{
    internal enum PanelCommand { None, Apply, Toggle, Language }

    // 窗口只编辑草稿，按下应用后由主循环校验房主身份并提交一次。
    internal sealed class TempoPanel
    {
        internal bool Visible, Solo;
        internal Tempo Draft;
        internal PanelCommand Pending;
        internal int Choice;
        private Tempo original, custom;
        private bool writable, alone, enabled, oldSolo;
        private string role, state;
        private int originalChoice;
        private const int W = 624, H = 652, Track = 180, Length = 248;
        private float left, top, scale = 1f, dragX, dragY;
        private bool positioned;
        private int sliding = -1, down;
        private GUIStyle label;
        private Font font;
        private Event ev;
        private float mx, my;
        private bool paint;
        private string hint;

        // 界面语言只属于本机。它不进入速度编码，也不会占用队员的同步消息。
        internal bool English;
        internal string T(string zh, string en) { return English ? en : zh; }
        private static readonly string[] EnglishNames = { "Walk & sneak", "Boats & airships", "Turn panel", "Focus transfer",
                                                         "Normal rolls", "Event rolls", "Result display", "Attacks" };
        private static readonly string[] EnglishTips = {
            "Speed up walking and sneaking without changing movement costs.",
            "Speed up travel by boat or airship. Arrival checks still apply.",
            "Shorten the opening, pause and fade of the turn panel.",
            "Move Focus into the roll slots faster. The cost stays the same.",
            "Shorten movement and combat rolls and the shared slot pop-up.",
            "Shorten checks at events and some dungeon encounters.",
            "Higher values show results for less time, with a minimum reading time.",
            "Boost the clock during skippable attacks. Use 1.00× to disable." };
        internal static readonly string[] EnglishPresets = { "Gentle", "Standard", "Fast", "My settings" };
        private static readonly string[] Names = { "步行与潜行", "船只与飞艇", "回合面板", "专注点飞入",
                                                   "普通掷骰", "遭遇掷骰", "结果停留", "攻击动作" };
        private static readonly string[] Tips = {
            "加快陆地走格与潜行，移动点消耗不变。",
            "加快船只与飞艇移动，保留到达确认。",
            "缩短回合开始时面板的展开、等待和淡出。",
            "加快专注点飞入骰槽的动画，保留原版结算。",
            "缩短行动与战斗掷骰间隔，也会加快骰槽的弹出动画。",
            "缩短野外事件判定和部分地牢判定的等待时间。",
            "倍率越高，结果停留越短。保留最短阅读时间。",
            "仅在可快进的攻击中提高游戏时钟。1.00× 关闭自动加速。" };
        private static readonly string[] Presets = { "轻快", "推荐", "快速", "我的设置" };
        private static readonly Color Ink = Rgb(0x112029), Slate = Rgb(0x1A303B),
            Line = Rgb(0x35515C), Text = Rgb(0xF3F3E8), Muted = Rgb(0xACC2C4),
            Gold = Rgb(0xF4C471), Mint = Rgb(0x74DFBF), Bright = Rgb(0xFFE1A3);

        private static Color Rgb(int value)
        {
            return new Color(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f,
                (value & 255) / 255f, 1f);
        }

        internal void Open(Tempo start, int choice, bool test)
        {
            Visible = true;
            Pending = PanelCommand.None;
            original = Draft = start;
            oldSolo = Solo = test;
            originalChoice = Choice = choice;
            down = 0;
            sliding = -1;
        }

        internal void Close()
        {
            Visible = false;
            Pending = PanelCommand.None;
            down = 0;
            sliding = -1;
        }

        // 名单或身份变化时丢弃旧权限下的草稿。客机始终显示当前生效的数值。
        internal void Refresh(string who, string status, bool edit, bool one, bool on,
                              Tempo selected, Tempo saved, int choice, bool test)
        {
            if (Visible && (edit != writable || alone != one || role != who))
                Open(selected, choice, test);
            role = who;
            state = status;
            writable = edit;
            alone = one;
            enabled = on;
            custom = saved;
            if (!edit)
            {
                Draft = selected;
                Choice = choice;
                Solo = false;
            }
        }

        internal void Pick(int index)
        {
            if (!writable) return;
            Choice = index;
            Draft = index == 0 ? custom : Tempo.Preset(index);
        }

        internal string StateText(string code)
        {
            switch (code)
            {
                case "LINKED": return T("已同步","Synced");
                case "SOLO TEST": return T("单人试调","Solo test");
                case "SYNC": return T("同步中","Syncing");
                case "WAIT MOD": return T("等待全员确认","Waiting for players");
                case "WAIT HOST MOD": return T("等待房主插件","Waiting for host mod");
                case "WAIT HOST": return T("等待房主","Waiting for host");
                case "WAIT ROOM": return T("等待进房","Joining room");
                case "WAIT PLAYERS": return T("等待队友","Waiting for party");
                case "ON": return T("已启用","Enabled");
                case "OFF": return T("已关闭","Off");
                default: return T("准备中","Preparing");
            }
        }

        private void EnsureStyle()
        {
            if (label != null) return;
            font = Font.CreateDynamicFontFromOSFont(new string[] {
                "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 18);
            label = new GUIStyle(GUI.skin.label);
            if (font != null) label.font = font;
            label.padding = new RectOffset(0,0,0,0);
            label.richText = false;
            label.wordWrap = false;
        }

        internal void Dispose()
        {
            if (font != null) UnityEngine.Object.Destroy(font);
            font = null;
            label = null;
        }

        private Rect Box(float x, float y, float w, float h)
        {
            return new Rect(left+x*scale, top+y*scale, w*scale, h*scale);
        }

        private void Fill(float x, float y, float w, float h, Color color)
        {
            if (!paint || w <= 0 || h <= 0) return;
            GUI.color = color;
            GUI.DrawTexture(Box(x,y,w,h), Texture2D.whiteTexture);
        }

        private void Caption(float x, float y, float w, float h, string value, int size, Color color,
                             TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            if (!paint) return;
            GUI.color = Color.white;
            label.normal.textColor = color;
            label.alignment = align;
            label.fontSize = Math.Max(10, (int)Math.Round(size * scale));
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(Box(x,y,w,h), value, label);
        }

        private bool Over(float x, float y, float w, float h)
        {
            return mx >= x && mx < x+w && my >= y && my < y+h;
        }

        // 只有在同一按钮按下并放开才执行，拖过应用按钮不会误提交。
        private bool Button(int id, int x, int y, int w, int h, string title, bool selected, bool active)
        {
            bool hover = active && Over(x,y,w,h);
            if (hover && ev.type == EventType.MouseDown && ev.button == 0) down = id;
            bool click = hover && ev.type == EventType.MouseUp && ev.button == 0 && down == id;
            Color bg = selected ? (hover ? Bright : Gold) : (hover ? Line : Slate);
            Fill(x,y,w,h,active ? bg : Ink);
            if (selected && active) Fill(x,y+h-2,w,2,Rgb(0xC18E44));
            Caption(x,y,w,h,title,16,!active ? Muted : (selected ? Ink : Text),
                    TextAnchor.MiddleCenter, selected);
            return click;
        }

        private void Section(int y, string title)
        {
            Caption(26,y,172,26,title,15,Gold,TextAnchor.MiddleLeft,true);
            int offset = English ? 184 : 134;
            Fill(offset,y+13,W-offset-28,1,Line);
        }

        // 拖动使用相对位置换算到每项刻度，再按 0.05 倍取整。
        private void Row(int index, int y)
        {
            int max = Tempo.Max(index);
            int step = Draft.Step(index);
            bool over = Over(15,y,W-30,40);
            if (over || sliding == index) hint = T(Tips[index], EnglishTips[index]);
            if (over) Fill(14,y,W-28,40,Slate);
            if (writable && ev.type == EventType.MouseDown && ev.button == 0 && Over(Track-8,y,Length+16,40))
            {
                sliding = index;
                down = 0;
            }
            if (writable && sliding == index && (ev.type == EventType.MouseDrag ||
                ev.type == EventType.MouseDown || ev.type == EventType.MouseUp))
                step = (int)Math.Round((mx - Track) * max / Length, MidpointRounding.AwayFromZero);
            if (writable)
            {
                if (Button(20+index*2,451,y+6,29,28,"−",false,true)) step--;
                if (Button(21+index*2,569,y+6,29,28,"+",false,true)) step++;
                Tempo next = Draft.Set(index, step);
                if (next.Code != Draft.Code) { Draft = next; Choice = 0; }
            }
            if (!paint) return;
            float done = Length * Draft.Step(index) / (float)max;
            Color accent = writable ? Gold : Mint;
            Caption(28,y,143,40,T(Names[index],EnglishNames[index]),English ? 15 : 17,Text);
            Fill(Track,y+18,Length,5,Line);
            Fill(Track,y+18,done,5,accent);
            for (int mark=10;mark<max;mark+=10)
                Fill(Track + Length*mark/(float)max,y+17,1,7,Ink);
            float knob = Track+done;
            Fill(knob-7,y+12,14,17,Ink);
            Fill(knob-5,y+13,10,15,sliding == index ? Mint : accent);
            Caption(481,y,87,40,Draft.Speed(index).ToString("0.00",CultureInfo.InvariantCulture)+"×",
                    17,accent,TextAnchor.MiddleCenter,true);
        }

        private void Layout()
        {
            scale = Math.Min(1.5f, Math.Min(Screen.width / 1150f, Screen.height / 910f));
            scale = Math.Min(scale, Math.Min((Screen.height-12f)/H,(Screen.width-12f)/W));
            scale = Math.Max(0.35f, scale);
            if (!positioned)
            {
                left = (Screen.width - W*scale)/2f;
                top = (Screen.height - H*scale)/2f;
                positioned = true;
            }
            if (down == -1 && ev.type == EventType.MouseDrag)
            {
                left = ev.mousePosition.x - dragX;
                top = ev.mousePosition.y - dragY;
            }
            left = Math.Max(0f, Math.Min(left, Screen.width-W*scale));
            top = Math.Max(0f, Math.Min(top, Screen.height-H*scale));
            mx = (ev.mousePosition.x-left)/scale;
            my = (ev.mousePosition.y-top)/scale;
            if (ev.type == EventType.MouseDown && ev.button == 0 && Over(0,0,435,65))
            {
                down = -1;
                dragX = ev.mousePosition.x-left;
                dragY = ev.mousePosition.y-top;
            }
        }

        private void DrawWindow()
        {
            Layout();
            Fill(5,7,W,H,new Color(0,0,0,.32f));
            Fill(0,0,W,H,Line);
            Fill(1,1,W-2,H-2,Ink);
            Fill(1,1,W-2,65,Slate);
            Fill(0,0,W,3,Gold);
            for (int i=0;i<3;i++) Fill(26+i*8,35-i*6,5,12+i*6,Gold);
            Caption(65,10,189,48,T("动画速度","Animation speed"),English ? 20 : 24,Text,TextAnchor.MiddleLeft,true);
            string owner = role=="LOCAL" ? T("本地","Local") : role=="HOST" ? T("房主","Host") : T("队友 · 只读","Guest · Read only");
            Caption(249,9,176,23,owner,14,Muted,TextAnchor.MiddleRight);
            Caption(249,30,176,27,StateText(state),15,
                    state=="LINKED" || state=="ON" || state=="SOLO TEST" ? Mint : Gold,TextAnchor.MiddleRight);
            if (Button(14,442,15,110,38,T("F5  English","F5  中文"),false,true))
                Pending=PanelCommand.Language;
            if (Button(1,558,14,44,40,"×",false,true)) { Close(); return; }
            if (writable)
            {
                Caption(27,79,75,37,T("预设","Presets"),16,Muted);
                for (int i=0;i<4;i++)
                {
                    int pick = (i+1)%4;
                    string title = i==3 && Choice==0 && Draft.Code!=custom.Code ? T("自定义","Custom") : T(Presets[i],EnglishPresets[i]);
                    if (Button(2+i,95+i*128,79,119,37,title,Choice==pick,true)) Pick(pick);
                }
            }
            else Caption(28,79,570,37,T("当前生效的倍率由房主统一设置。","These speeds follow the host’s settings."),16,Muted);

            Section(128,T("移动与回合","Travel & turns"));
            Section(334,T("掷骰与战斗","Rolls & combat"));
            hint = writable ? T("拖动滑条或点击 − / + 微调，每次 0.05 倍。1.00× 保留原速。","Drag or use − / + to adjust by 0.05×. Use 1.00× for normal speed.")
                            : T("此窗口只供查看。房主应用设置后，全队自动同步。","Read only. Changes sync automatically when the host applies them.");
            for (int i=0;i<8;i++) Row(i,157+(i%4)*42+(i/4)*206);
            if (alone && writable && (Over(25,581,220,59) || my < 150 || !Over(15,150,594,382)))
                hint = Solo ? T("应用后可独自测试动画。队友加入时，自动切回全队确认。","Test alone until a teammate joins. Party sync then resumes.") :
                              T("想一个人测联机房间的速度？打开左下角的开关，再点击应用。","To try speeds alone in an online room, turn on Solo test and apply.");
            if (writable && Over(479,79,119,37)) hint = T("点这里可调回上次保存的自定义倍率。","Restore your last saved custom speeds.");
            Caption(28,533,575,28,hint,14,Muted);
            Fill(26,570,W-52,1,Line);
            if (writable)
            {
                if (alone)
                {
                    if (Button(9,26,588,205,43,"",false,true)) Solo=!Solo;
                    Fill(40,600,38,19,Solo ? Mint : Line);
                    Fill(Solo ? 61 : 43,603,14,13,Solo ? Ink : Text);
                    Caption(91,588,138,43,T("单人联机试调","Solo test"),16,Solo ? Mint : Text);
                }
                else if (Button(10,26,588,145,43,enabled ? T("关闭加速","Disable") : T("开启加速","Enable"),false,true))
                    Pending = PanelCommand.Toggle;
                if (Button(11,285,588,104,43,T("撤销","Undo"),false,true))
                {
                    Draft = original;
                    Choice = originalChoice;
                    Solo = oldSolo;
                }
                string action = alone ? (Solo ? T("应用并试调","Apply & test") : T("保存并等待队友","Save & wait")) :
                    (!enabled ? T("应用并开启加速","Apply & enable") : role=="HOST" ? T("应用并同步","Apply & sync") : T("应用设置","Apply"));
                if (Button(12,402,588,196,43,action,true,true)) Pending=PanelCommand.Apply;
            }
            else if (Button(13,402,588,196,43,T("关闭","Close"),true,true)) Close();
        }

        // 保存并还原 IMGUI 全局样式，以免影响本游戏或其他模组绘制。
        internal void Draw(string notice)
        {
            if (!Visible && string.IsNullOrEmpty(notice)) return;
            ev = Event.current;
            if (ev == null || ev.type == EventType.Layout) return;
            paint = ev.type == EventType.Repaint;
            Color previous = GUI.color;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -30000;
                EnsureStyle();
                if (!Visible)
                {
                    if (!paint) return;
                    float keepLeft=left, keepTop=top, keepScale=scale;
                    scale = Math.Max(.7f,Math.Min(1.45f,Screen.height/900f));
                    left = (Screen.width-460*scale)*.5f;
                    top = 23*scale;
                    Fill(0,0,460,40,Ink);
                    Fill(0,0,4,40,Gold);
                    Caption(4,0,456,40,notice,15,Text,TextAnchor.MiddleCenter);
                    left=keepLeft; top=keepTop; scale=keepScale;
                    return;
                }
                DrawWindow();
                if (ev.type==EventType.MouseUp) { down=0; sliding=-1; }
                if (ev.type==EventType.MouseUp || ev.type==EventType.MouseDown ||
                    ev.type==EventType.MouseDrag || ev.type==EventType.ScrollWheel) ev.Use();
            }
            finally { GUI.depth=depth; GUI.color=previous; }
        }
    }
}
