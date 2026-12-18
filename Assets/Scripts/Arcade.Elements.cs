using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const int OrbCols = 6, OrbRows = 5, ClockOrb = 6;
        private const float OrbBudget = 30f;
        private static readonly string[] OrbNames = { "", "Fire", "Leaf", "Water", "Sun", "Moon", "Time" };
        private static readonly int[] OrbStrongAgainst = { 0, 2, 3, 1, 5, 4, 0 };
        private static readonly int[] OrbPalette = { 0, 6, 5, 0, 2, 4, 1 };
        private CellView[] orbTiles;
        private int orbHeld, orbPointer, enemyKind, enemyHealth, enemyWave;
        private float orbSeconds;
        private int orbRecovery;
        private Text orbStatus;

        private void StartSliding()
        {
            orbHeld = -1;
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
            orbStatus = Label(body, "", 32, 65, Ink);
            orbTiles = MakeCells(body, OrbCols, OrbRows, 97, 5, null, 23, ButtonKind.Piece);
            for (int i = 0; i < orbTiles.Length; i++)
            {
                int cell = i;
                var tile = orbTiles[i].Button;
                tile.image.sprite = LoadArt("UI/circle_192");
                tile.image.raycastTarget = true;
                var trigger = tile.gameObject.AddComponent<EventTrigger>();
                void Bind(EventTriggerType type, Action<PointerEventData> handler)
                {
                    var entry = new EventTrigger.Entry { eventID = type };
                    entry.callback.AddListener(data => handler((PointerEventData)data));
                    trigger.triggers.Add(entry);
                }
                Bind(EventTriggerType.BeginDrag, data =>
                {
                    if (ended || GameplayPaused || orbHeld >= 0) return;
                    orbPointer = data.pointerId;
                    orbHeld = cell;
                });
                Bind(EventTriggerType.Drag, DragOrb);
                Bind(EventTriggerType.EndDrag, data =>
                {
                    if (orbHeld < 0 || data.pointerId != orbPointer) return;
                    if (!ended && !GameplayPaused) DragOrb(data);
                    orbHeld = -1;
                    if (!ended) ResolveOrbs();
                });
            }
            DrawOrbs();
            tick = () =>
            {
                if (orbHeld < 0) return;
                orbSeconds = Mathf.Max(0, orbSeconds - Time.unscaledDeltaTime);
                DrawOrbStatus();
                if (orbSeconds > 0) return;
                orbHeld = -1;
                ResolveOrbs();
            };
        }

        private void DragOrb(PointerEventData data)
        {
            if (orbHeld < 0 || orbPointer != data.pointerId || ended || GameplayPaused) return;
            for (int i = 0; i < orbTiles.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(orbTiles[i].Button.image.rectTransform,
                    data.position, data.pressEventCamera)) continue;
                if (i == orbHeld) return;
                while (i != orbHeld)
                {
                    int dx = i % OrbCols - orbHeld % OrbCols, dy = i / OrbCols - orbHeld / OrbCols;
                    int next = orbHeld + (Math.Abs(dx) >= Math.Abs(dy) ? Math.Sign(dx) : OrbCols * Math.Sign(dy));
                    (board[orbHeld], board[next]) = (board[next], board[orbHeld]);
                    orbHeld = next;
                }
                DrawOrbs();
                return;
            }
        }

        // Tens mark reinforced orbs. Intersecting runs of the same element form one combo.
        private int ClearOrbLines(ref int combos, out int boosts)
        {
            var matched = new bool[board.Length];
            for (int i = 0; i < board.Length; i++)
            {
                int k = board[i] % 10;
                if (i % OrbCols >= 2 && board[i-1] % 10 == k && board[i-2] % 10 == k)
                    matched[i] = matched[i-1] = matched[i-2] = true;
                if (i >= 2 * OrbCols && board[i-OrbCols] % 10 == k && board[i-2*OrbCols] % 10 == k)
                    matched[i] = matched[i-OrbCols] = matched[i-2*OrbCols] = true;
            }
            int damage = 0;
            boosts = 0;
            var queue = new Queue<int>();
            for (int i = 0; i < board.Length; i++)
            {
                if (!matched[i]) continue;
                int k = board[i] % 10, count = 0;
                combos++;
                queue.Enqueue(i);
                matched[i] = false;
                while (queue.Count > 0)
                {
                    int at = queue.Dequeue();
                    count++;
                    int power = (board[at] > 10 ? 3 : 1) * (OrbStrongAgainst[k] == enemyKind ? 2 : 1);
                    if (k == ClockOrb) orbRecovery += power;
                    damage += power;
                    board[at] = 0;
                    foreach (int n in Adjacent(at, OrbCols, OrbRows))
                        if (matched[n] && board[n] % 10 == k) { matched[n] = false; queue.Enqueue(n); }
                }
                if (count > 5) boosts++;
            }
            return damage;
        }

        private void ResolveOrbs()
        {
            int combos = 0, damage = 0, initial = 0;
            orbRecovery = 0;
            while (true)
            {
                int before = combos;
                damage += ClearOrbLines(ref combos, out int boosts);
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
            }
            orbSeconds = Mathf.Min(OrbBudget, Mathf.Max(0, orbSeconds - Mathf.Max(0, 3 - initial))
                + orbRecovery * .4f * combos);
            damage *= combos;
            score += damage;
            enemyHealth -= damage;
            if (combos > 0) PlayGameSound("pop");
            if (enemyHealth <= 0)
            {
                enemyWave++;
                enemyHealth = 100 * enemyWave;
                enemyKind = (enemyKind + random.Next(1, 5) - 1) % 5 + 1;
            }
            DrawOrbs();
            if (orbSeconds <= 0)
                Finish($"Time up. Damage {score}", revive: () => { orbSeconds = OrbBudget / 2; DrawOrbs(); });
            if (combos > 0) orbStatus.text += $"   x{combos}   -{damage}";
        }

        private void DrawOrbStatus() => SetGameStatus($"Score {score}", $"{orbSeconds:0.0}s");

        private void DrawOrbs()
        {
            DrawOrbStatus();
            orbStatus.text = $"{OrbNames[enemyKind]}   {enemyHealth} HP";
            orbStatus.color = PocketColors[OrbPalette[enemyKind]];
            for (int i = 0; i < board.Length; i++)
            {
                int k = board[i] % 10;
                Paint(orbTiles[i], i == orbHeld ? Ink : PocketColors[OrbPalette[k]],
                    board[i] > 10 ? "+" : "", true);
                PaintIcon(orbTiles[i], "Pocket/Orb"+k, Color.white);
                orbTiles[i].Text.alignment=TextAnchor.UpperRight;
                orbTiles[i].Text.transform.SetAsLastSibling();
            }
        }
    }
}
