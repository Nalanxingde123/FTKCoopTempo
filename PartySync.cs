using System;
using System.Globalization;
using Props = ExitGames.Client.Photon.Hashtable;

namespace FTKCoopTempo
{
    // 每人只改自己名下的一个 Photon 玩家属性。用版本化的键隔离不同实现。
    // P = 房主提议，A = 玩家确认，C = 含时间的决定，D = 已收到时间，O = 关闭，R = 请求重新确认。
    internal sealed class PartySync
    {
        internal const string Key = "ftk.cooptempo.110";
        private const int LeadMs = 900;
        private const int WaitLimitMs = 5000;
        private Room room;
        private PhotonPlayer local;
        private PhotonPlayer[] roster;
        private int leader;
        private string proposal, answer, commit, receipt;
        private long wanted, active;
        private int due, began;
        internal bool Host { get; private set; }
        internal string State { get; private set; }

        internal int Participants { get; private set; }

        private static string Read(PhotonPlayer player)
        {
            Props data = player.CustomProperties;
            return data != null && data.ContainsKey(Key) ? data[Key] as string : null;
        }

        private void Publish(string value)
        {
            if (Read(local) == value) return;
            Props delta = new Props();
            delta[Key] = value;
            local.SetCustomProperties(delta);
        }

        // 玩家属性可跨房间保留。离房后只删本插件的本地键，不清空别的模组数据。
        internal void Leave()
        {
            if (local != null && Read(local) != null)
            {
                if (!PhotonNetwork.offlineMode && PhotonNetwork.inRoom &&
                    ReferenceEquals(PhotonNetwork.room, room) && ReferenceEquals(PhotonNetwork.player, local))
                    Publish(null);
                else if (local.CustomProperties != null)
                    local.CustomProperties.Remove(Key);
            }
            room = null;
            local = null;
            roster = null;
            Host = false;
            Participants = 0;
            leader = 0;
            Reset();
            State = "WAIT ROOM";
        }

        private void Reset()
        {
            proposal = answer = commit = receipt = null;
            active = wanted = 0;
        }

        // PUN 1.85 在玩家增减时重建 playerList。用房间引用和房主编号区分同名重开。
        internal long Tick(long requested, bool soloTest)
        {
            if (PhotonNetwork.offlineMode || !PhotonNetwork.inRoom || PhotonNetwork.room == null ||
                PhotonNetwork.player == null || PhotonNetwork.masterClient == null)
            {
                Leave();
                return 0;
            }
            Room current = PhotonNetwork.room;
            PhotonPlayer me = PhotonNetwork.player;
            PhotonPlayer host = PhotonNetwork.masterClient;
            PhotonPlayer[] players = PhotonNetwork.playerList;
            if (!ReferenceEquals(room, current) || !ReferenceEquals(local, me) ||
                !ReferenceEquals(roster, players) || leader != host.ID)
            {
                Leave();
                room = current;
                local = me;
                leader = host.ID;
                roster = players;
            }
            Host = local.ID == leader && PhotonNetwork.isMasterClient;
            Participants = players == null ? 0 : players.Length;
            bool foundHost = false, foundSelf = false, valid = Participants > 0;
            if (valid)
            {
                foreach (PhotonPlayer peer in players)
                {
                    if (peer == null || peer.ID <= 0 || peer.IsInactive) { valid = false; break; }
                    if (peer.ID == leader) foundHost = true;
                    if (peer.ID == local.ID) foundSelf = true;
                }
            }
            // 单人试调只在当前名单确实只有房主时生效，不向房间广播设置。
            // 不将试调速度存入 active，队友进房后要重新走完整确认流程。
            if (Host && requested != 0 && (requested < 0 || !Tempo.IsValid(requested))) requested = 0;
            if (!valid || !foundHost || !foundSelf || Participants < 2)
            {
                Reset();
                Publish(null);
                if (soloTest && Host && Participants == 1 && valid && foundHost && foundSelf)
                {
                    State = "SOLO TEST";
                    return requested;
                }
                State = "WAIT PLAYERS";
                return 0;
            }
            int now = PhotonNetwork.ServerTimestamp;
            if (Host) Lead(requested, now);
            else Follow(Read(host), now);

            if (proposal == null) return 0;
            // 客机收到具体切换时间后再回执。房主和每位客机都要看到所有回执才生效。
            bool delivered = commit != null;
            if (delivered)
            {
                foreach (PhotonPlayer peer in roster)
                    if (peer.ID != leader && Read(peer) != receipt) { delivered = false; break; }
            }
            if (!delivered)
            {
                // 改档时沿用上次确认的速度。超时仍缺确认则回到原版，绝不强制开档。
                if (unchecked(now - began) >= WaitLimitMs)
                {
                    active = 0;
                    State = "WAIT MOD";
                }
                else State = "SYNC";
            }
            else if (unchecked(now - due) >= 0)
            {
                active = wanted;
                State = "LINKED";
            }
            else State = "SYNC";
            return active;
        }

        private void Begin(string packet, long code, int now)
        {
            proposal = packet;
            answer = "A" + packet.Substring(1);
            receipt = "D" + packet.Substring(1);
            wanted = code;
            began = now;
            commit = null;
        }

        // 每次改档都要新凭据，旧房间或上一档的确认无效。等待和游戏帧率无关。
        private void Lead(long code, int now)
        {
            if (code == 0)
            {
                Reset();
                Publish("O");
                State = "OFF";
                return;
            }
            if (proposal == null || wanted != code)
            {
                string id = Guid.NewGuid().ToString("N");
                Begin("P" + id + "/" + code.ToString(CultureInfo.InvariantCulture), code, now);
            }
            bool ready = true;
            foreach (PhotonPlayer peer in roster)
            {
                if (peer.ID == leader) continue;
                string value = Read(peer);
                if (value != answer && (commit == null || value != receipt)) { ready = false; break; }
            }

            if (commit != null && !ready)
            {
                // 有人丢失了确认或重连。放弃旧决定，重新等待全员。
                Reset();
                Publish("O");
                State = "WAIT PLAYERS";
                return;
            }
            if (commit == null && ready)
            {
                // Photon 的服务器毫秒计数会回绕，所有差值都按有符号 32 位处理。
                due = unchecked(now + LeadMs);
                commit = "C" + proposal.Substring(1) + "/" + due.ToString(CultureInfo.InvariantCulture);
            }
            Publish(commit ?? proposal);
        }

        // P + 32 位十六进制请求编号 + / + 十进制设置码。
        // 设置码先检查十进制格式和整数溢出，再由 Tempo 逐项校验滑条范围。
        private static bool TryReadProposal(string packet, out long code)
        {
            code = 0;
            if (packet.Length < 35 || packet.Length > 53 || packet[0] != 'P' ||
                packet[33] != '/' || packet[34] == '0') return false;
            for (int i = 1; i <= 32; i++)
            {
                char c = packet[i];
                if ((c < '0' || c > '9') && (c < 'a' || c > 'f')) return false;
            }
            for (int i = 34; i < packet.Length; i++)
                if (packet[i] < '0' || packet[i] > '9') return false;
            return long.TryParse(packet.Substring(34), NumberStyles.None, CultureInfo.InvariantCulture, out code)
                && code > 0 && Tempo.IsValid(code);
        }

        // 决定必须绑定本轮提议。时间戳只接受标准的带符号十进制，兼容回绕及稍迟到达的消息。
        private bool TryReadCommit(string packet, int now, out int stamp)
        {
            stamp = 0;
            if (proposal == null || commit != null || packet.Length <= proposal.Length + 1 ||
                packet.Length > proposal.Length + 12 || packet[0] != 'C' ||
                !packet.StartsWith("C" + proposal.Substring(1) + "/", StringComparison.Ordinal)) return false;
            string value = packet.Substring(proposal.Length + 1);
            if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out stamp) ||
                stamp.ToString(CultureInfo.InvariantCulture) != value) return false;
            int delta = unchecked(stamp - now);
            return delta >= -60000 && delta <= 10000;
        }

        // 客机只读取当前房主的记录。未亲自确认过的决定（例如上局缓存）一律拒绝。
        private void Follow(string packet, int now)
        {
            if (packet == null || packet == "O")
            {
                Reset();
                Publish(null);
                State = packet == null ? "WAIT HOST MOD" : "OFF";
                return;
            }
            if (packet == commit || packet == proposal)
            {
                Publish(commit == null ? answer : receipt);
                return;
            }
            long code;
            int stamp;
            if (TryReadProposal(packet, out code))
            {
                Begin(packet, code, now);
                Publish(answer);
                return;
            }
            if (TryReadCommit(packet, now, out stamp))
            {
                commit = packet;
                due = stamp;
                Publish(receipt);
                return;
            }
            Reset();
            Publish("R");
            State = "WAIT HOST";
        }
    }
}
