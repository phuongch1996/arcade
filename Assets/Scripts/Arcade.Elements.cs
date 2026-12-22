using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const int OrbCols = 6, OrbRows = 5, ClockOrb = 6;
        private const float OrbBudget = 30f, OrbStep = 116f;
        private string OrbScoreKey => "score.SlidingPuzzle.rules2" + levelSets[Game.SlidingPuzzle][0].record;
        private const string OrbSaveKey = "elements.round.1";
        private static readonly int[] OrbStrongAgainst = { 0, 2, 3, 1, 5, 4, 0 };
        private static readonly Color32[] OrbColors = {
            default, new(255,125,37,255), new(0,190,104,255), new(0,172,225,255),
            new(250,192,8,255), new(88,80,223,255), new(245,89,152,255)
        };

        [Serializable]
        private sealed class OrbSave
        {
            public int[] cells;
            public int wave, kind, health, points, paid;
            public float seconds;
            public bool revived;
        }

        private OrbSave orbResume;
        private int orbHeld, orbPointer, enemyKind, enemyHealth, enemyWave, orbRecovery;
        private float orbSeconds;
        private bool orbSwapped;

        private static OrbSave ReadOrbRound()
        {
            if (!PlayerPrefs.HasKey(OrbSaveKey)) return null;
            OrbSave s;
            try { s = JsonUtility.FromJson<OrbSave>(PlayerPrefs.GetString(OrbSaveKey)); }
            catch (ArgumentException) { return null; }
            if (s?.cells == null || s.cells.Length != OrbCols * OrbRows || s.wave < 1 || s.wave > 10000 ||
                s.health < 1 || s.health > s.wave * 100 || s.kind < 1 || s.kind > 5 || s.points < 0 ||
                s.paid < 0 || s.paid > s.points / 100 || !(s.seconds > 0 && s.seconds <= OrbBudget)) return null;
            foreach (int value in s.cells)
                if (!(value is >= 1 and <= 6 or >= 11 and <= 15)) return null;
            return s;
        }

        private void SaveOrbRound()
        {
            if (orbSeconds <= 0) PlayerPrefs.DeleteKey(OrbSaveKey);
            else PlayerPrefs.SetString(OrbSaveKey, JsonUtility.ToJson(new OrbSave {
                cells = board, kind = enemyKind, health = enemyHealth, wave = enemyWave,
                points = score, seconds = orbSeconds, revived = usedRevive, paid = goldPaidThisRun
            }));
            PlayerPrefs.Save();
        }

        private void ShowOrbOptions()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            var saved = ReadOrbRound();
            BuildOrbLegend();
            SetGameStatus("0","Best " + PlayerPrefs.GetInt(OrbScoreKey));
            gameStatusPanel.gameObject.AddComponent<CanvasGroup>().alpha = .42f;
            var panel = BeatBox(gameViewport,"Element options",0,0,454,178,DotBackground).rectTransform;
            orbRoot = panel;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            BeatText(panel,"Element Clash",0,6,454,66,38);
            var resume = SetupAction(panel,82,66,31,"Continue",paired:true,shadow:true);
            var start = SetupAction(panel,82,66,31,paired:true,shadow:true);
            BeatClick(resume,() => {
                if (saved == null) return;
                orbResume = saved;
                BeginLevel(Game.SlidingPuzzle,0,seedSource.Next());
            }).interactable = saved != null;
            if (saved == null)
            {
                resume.color = new Color32(65,69,82,255);
                resume.GetComponentInChildren<Text>().color = new Color32(155,160,175,255);
            }
            BeatClick(start,() => BeginLevel(Game.SlidingPuzzle,0,seedSource.Next()));
        }

        private void StartSliding()
        {
            orbHeld = -1;
            orbSwapped = false;
            orbSteps.Clear();
            orbPhase = OrbPhase.Idle;
            orbFeedback = 0;
            var saved = orbResume;
            orbResume = null;
            if (saved != null)
            {
                board = saved.cells;
                enemyWave = saved.wave;
                enemyKind = saved.kind;
                enemyHealth = saved.health;
                orbSeconds = saved.seconds;
                score = saved.points;
                usedRevive = saved.revived;
                goldPaidThisRun = saved.paid;
            }
            else
            {
                enemyWave = 1;
                enemyKind = random.Next(1, 6);
                enemyHealth = 100;
                orbSeconds = OrbBudget;
                board = new int[OrbCols * OrbRows];
                for (int i = 0; i < board.Length; i++)
                {
                    int k;
                    do k = random.Next(1, 7);
                    while ((i % OrbCols >= 2 && board[i-1] == k && board[i-2] == k) ||
                           (i >= 2 * OrbCols && board[i-OrbCols] == k && board[i-2*OrbCols] == k));
                    board[i] = k;
                }
                SaveOrbRound();
            }
            BuildOrbCourt();
            BindPlayInput(orbGrid,PressOrb,DragOrb,p => {
                if (orbHeld < 0 || orbPointer != playInput.PointerId) return;
                DragOrb(p);
                ReleaseOrb();
            });
            tick = () => AdvanceOrbs(Time.unscaledDeltaTime);
        }

        // All board coordinates are measured from the upper-left corner of the grid.
        private static Vector2 OrbPoint(int i) =>
            new Vector2(i % OrbCols + .5f, -(i / OrbCols + .5f)) * OrbStep;

        private Vector2 OrbLocal(Vector2 p)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(orbGrid,p,canvas.worldCamera,out var local);
            return new Vector2(Mathf.Clamp(local.x,0,OrbCols*OrbStep-1),Mathf.Clamp(local.y,1-OrbRows*OrbStep,0));
        }

        private static int OrbIndex(Vector2 p) => (int)(p.x / OrbStep) + OrbCols * (int)(-p.y / OrbStep);

        private void PressOrb(Vector2 point)
        {
            if (orbHeld >= 0 || orbPhase != OrbPhase.Idle) return;
            orbPointer = playInput.PointerId;
            orbHeld = OrbIndex(OrbLocal(point));
            orbTiles[orbHeld].root.SetAsLastSibling();
        }

        private void DragOrb(Vector2 point)
        {
            if (orbHeld < 0 || playInput.PointerId != orbPointer) return;
            var local = OrbLocal(point);
            int target = OrbIndex(local);
            // Corners between discs are neutral. Crossing a corner on a
            // diagonal must not register a horizontal swap first.
            if (target != orbHeld && (local - OrbPoint(target)).sqrMagnitude <= 54f * 54f)
            {
                orbSwapped = true;
                MoveOrb(target);
            }
            var tile = orbTiles[orbHeld].root;
            tile.anchoredPosition = local;
            tile.localScale = Vector3.one * 1.08f;
        }

        // A diagonal is one swap. Interpolate missed cells on a quick swipe.
        private void MoveOrb(int target)
        {
            int x = orbHeld % OrbCols, y = orbHeld / OrbCols;
            int dx = target % OrbCols - x, dy = target / OrbCols - y;
            int count = Math.Max(Math.Abs(dx),Math.Abs(dy));
            for (int j = 1; j <= count; j++)
            {
                float t = j / (float)count;
                int next = x + Mathf.RoundToInt(dx*t) + OrbCols * (y + Mathf.RoundToInt(dy*t));
                (board[orbHeld],board[next]) = (board[next],board[orbHeld]);
                (orbTiles[orbHeld],orbTiles[next]) = (orbTiles[next],orbTiles[orbHeld]);
                orbHeld = next;
                PlayGameSound("click", .35f);
            }
        }

        private void ReleaseOrb()
        {
            orbTiles[orbHeld].root.localScale = Vector3.one;
            orbHeld = -1;
            if (!orbSwapped && orbSeconds > 0)
            {
                SaveOrbRound();
                return;
            }
            orbSwapped = false;
            ResolveOrbs();
        }

        // A turn is committed once. The view then replays hits and falls in order,
        // so leaving during an animation cannot roll back the move or duplicate its reward.
        private sealed class OrbEvent
        {
            public int[] cells, refill;
            public int kind, damage, combo;
        }
        private readonly Queue<OrbEvent> orbSteps = new();

        // Tens mark reinforced orbs. Intersecting runs of the same element form one combo.
        private int ClearOrbLines(ref int combos, out int boosts, int priorDamage = 0)
        {
            var matched = new bool[board.Length];
            for (int i = 0; i < board.Length; i++)
            {
                int k = board[i] % 10;
                if (k == 0) continue;
                if (i % OrbCols >= 2 && board[i-1] % 10 == k && board[i-2] % 10 == k)
                    matched[i] = matched[i-1] = matched[i-2] = true;
                if (i >= 2 * OrbCols && board[i-OrbCols] % 10 == k && board[i-2*OrbCols] % 10 == k)
                    matched[i] = matched[i-OrbCols] = matched[i-2*OrbCols] = true;
            }
            int damage = 0;
            boosts = 0;
            var group = new List<int>();
            for (int i = 0; i < board.Length; i++)
            {
                if (!matched[i]) continue;
                int k = board[i] % 10, power = 0;
                group.Clear();
                group.Add(i);
                matched[i] = false;
                for (int j = 0; j < group.Count; j++)
                {
                    int at = group[j];
                    power += board[at] > 10 ? 3 : 1;
                    board[at] = 0;
                    foreach (int n in Adjacent(at, OrbCols, OrbRows))
                        if (matched[n] && board[n] % 10 == k) { matched[n] = false; group.Add(n); }
                }
                if (OrbStrongAgainst[k] == enemyKind) power *= 2;
                if (k == ClockOrb) orbRecovery += power;
                if (group.Count > 5) boosts++;
                damage += power;
                orbSteps.Enqueue(new OrbEvent { cells = group.ToArray(), kind = k, damage = priorDamage + damage, combo = ++combos });
            }
            return damage;
        }

        private void ResolveOrbs()
        {
            int combos = 0, damage = 0, initial = 0;
            orbSteps.Clear();
            orbRecovery = 0;
            while (true)
            {
                int before = combos;
                damage += ClearOrbLines(ref combos, out int boosts, damage);
                if (before == combos) break;
                if (before == 0) initial = combos;
                for (int x = 0; x < OrbCols; x++)
                {
                    int dest = board.Length - OrbCols + x;
                    for (int i = dest; i >= 0; i -= OrbCols)
                        if (board[i] != 0) { board[dest] = board[i]; dest -= OrbCols; }
                    for (; dest >= 0; dest -= OrbCols)
                    {
                        board[dest] = random.Next(1, 7);
                        if (boosts > 0 && board[dest] != ClockOrb) { board[dest] += 10; boosts--; }
                    }
                }
                orbSteps.Enqueue(new OrbEvent { refill = (int[])board.Clone() });
            }
            orbSeconds = Mathf.Min(OrbBudget, Mathf.Max(0, orbSeconds - Mathf.Max(0, 3 - initial))
                + orbRecovery * .4f * combos);
            score += damage * combos;
            enemyHealth -= damage * combos;
            orbDefeated = enemyHealth <= 0;
            if (orbDefeated)
            {
                enemyWave++;
                enemyHealth = 100 * enemyWave;
                enemyKind = (enemyKind + random.Next(1, 5) - 1) % 5 + 1;
            }
            SaveOrbRound();
            orbElapsed = 0;
            orbPhase = OrbPhase.Settle;
            DrawOrbTime();
        }
    }
}
