using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float ScanSide = 644;
        private int[] scanValues;
        private ScanTile[] scanTiles;
        private int scanNext, scanTimeMs;
        private RectTransform scanRoot;
        private Text scanClock, scanTimeBest;

        private sealed class ScanTile
        {
            public Image face;
            public Text label;
            public Color tint;
            public float errorUntil, releaseUntil;
            public int? pointer;
        }

        private static string ScanTimeKey(int size) => "time.Schulte." + size;
        private static string ScanScoreKey(int size) => "score.Schulte.speed." + size;

        private void BuildScanHud(int size)
        {
            var clock = Element("Schulte clock", toolbarCenter);
            clock.anchorMin = clock.anchorMax = clock.pivot = Vector2.one * .5f;
            clock.sizeDelta = new Vector2(286,72);
            scanClock = BeatText(clock,"00:00.000",0,0,286,44,39);
            scanTimeBest = BeatText(clock,"",0,44,286,28,22);
            ShowScanRecords(size);
        }

        private void ShowScanRecords(int size)
        {
            int bestMs = PlayerPrefs.GetInt(ScanTimeKey(size));
            scanTimeBest.text = bestMs > 0 ? "Best " + FormatRunTime(bestMs) : "Best -";
            SetGameStatus("0","Best " + PlayerPrefs.GetInt(ScanScoreKey(size)));
        }

        private void ShowScanOptions(LevelPreset[] presets)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            int min = presets.Min(p=>p.columns), max = presets.Max(p=>p.columns);
            int size = Mathf.Clamp(PlayerPrefs.GetInt("schulte.size",min),min,max);
            BuildScanHud(size);
            scanRoot = BeatBox(gameViewport,"Schulte options",0,0,490,254,DotBackground).rectTransform;
            scanRoot.anchorMin = scanRoot.anchorMax = scanRoot.pivot = Vector2.one * .5f;
            BeatText(scanRoot,"Schulte Table",0,4,490,58,37);
            var slider = BeatRange(scanRoot,"Size",74,350,min,max,size,n=>{
                size = n;
                ShowScanRecords(n);
            },numeric:true);
            var fill = BeatBox(slider.transform,"Size fill",0,0,0,68,new Color32(43,174,192,255)).rectTransform;
            fill.SetAsFirstSibling();
            void Fill(float _) => fill.sizeDelta = new Vector2(350 * slider.normalizedValue,68);
            slider.onValueChanged.AddListener(Fill);
            Fill(size);
            var start = SetupAction(scanRoot,164,66,32,shadow:true);
            BeatClick(start,()=>{
                PlayerPrefs.SetInt("schulte.size",size);
                PlayerPrefs.Save();
                // The original preset order starts with 5x5, not 3x3.
                BeginLevel(Game.Schulte,Array.FindIndex(presets,p=>p.columns==size),seedSource.Next());
            });
            FadeIn(scanRoot);
        }

        private void StartScan()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            int size = level.columns;
            scanValues = Enumerable.Range(1,size*size).ToArray();
            Shuffle(scanValues);
            scanNext = 1;
            scanTimeMs = 0;
            BuildScanHud(size);
            scanRoot = Element("Schulte table",gameViewport);
            scanRoot.anchorMin = scanRoot.anchorMax = scanRoot.pivot = Vector2.one * .5f;
            scanRoot.sizeDelta = Vector2.one * ScanSide;
            scanTiles = new ScanTile[scanValues.Length];
            float step = ScanSide / size;
            int fontSize = Mathf.RoundToInt(Mathf.Min(66,264f/size));
            for(int i=0;i<scanValues.Length;i++)
            {
                var tint = NumberPalette[random.Next(NumberPalette.Length)];
                float x = (i%size)*step + 2, y = (i/size)*step + 2;
                float side = step - 4;
                var frame = BeatBox(scanRoot,"Cell "+scanValues[i],x,y,side,side,Color.Lerp(tint,Color.black,.3f));
                var face = BeatBox(frame.transform,"Face",0,0,side,side-6,tint);
                var label = BeatText(face.transform,scanValues[i].ToString(),0,0,side,side-6,fontSize);
                scanTiles[i] = new ScanTile { face=face,label=label,tint=tint };
            }
            BindPlayInput(scanRoot,PressScan,release:ReleaseScan);
            tick = TickScan;
            FadeIn(scanRoot);
        }

        private int ScanCell(Vector2 point)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(scanRoot,point,canvas.worldCamera,out var local))
                return -1;
            float step = ScanSide / level.columns;
            float x = local.x + ScanSide/2, y = ScanSide/2 - local.y;
            if(x<0 || y<0 || x>=ScanSide || y>=ScanSide) return -1;
            if(x%step<2 || y%step<2 || x%step>step-2 || y%step>step-2) return -1;
            return (int)(y/step)*level.columns + (int)(x/step);
        }

        private void PressScan(Vector2 point)
        {
            int cell = ScanCell(point);
            if(cell<0) return;
            var tile = scanTiles[cell];
            tile.pointer = playInput.PointerId;
            PaintScan(tile);
        }

        private void ReleaseScan(Vector2 point)
        {
            int cell = ScanCell(point);
            bool hit = cell>=0 && scanTiles[cell].pointer==playInput.PointerId;
            foreach(var tile in scanTiles)
            {
                if(tile.pointer!=playInput.PointerId) continue;
                tile.pointer = null;
                PaintScan(tile);
            }
            if(hit) TapScan(cell);
        }

        private void PaintScan(ScanTile tile)
        {
            float press = tile.pointer.HasValue ? 1 : Mathf.SmoothStep(0,1,(tile.releaseUntil-gameplayTime)/.1f);
            float error = Mathf.Clamp01((tile.errorUntil-gameplayTime)/.12f);
            Color face = Color.Lerp(tile.tint,Color.black,.45f*press);
            tile.face.color = Color.Lerp(face,Color.red,.8f*error);
            tile.label.color = Color.white;
            tile.face.rectTransform.anchoredPosition = Vector2.down*(press*5);
        }

        private void TickScan()
        {
            scanTimeMs = Mathf.FloorToInt(gameplayTime*1000);
            scanClock.text = FormatRunTime(scanTimeMs);
            foreach(var tile in scanTiles)
            {
                bool cancelled = tile.pointer.HasValue && !playInput.IsHeld(tile.pointer.Value);
                if(!cancelled && tile.releaseUntil==0 && tile.errorUntil==0) continue;
                if(cancelled) tile.pointer=null;
                if(gameplayTime>=tile.errorUntil) tile.errorUntil=0;
                if(gameplayTime>=tile.releaseUntil) tile.releaseUntil=0;
                PaintScan(tile);
            }
        }

        private static int ScanScore(int points,float target,float seconds) =>
            Mathf.FloorToInt(points * Mathf.Clamp(target/Mathf.Max(.001f,seconds),.5f,5f));

        private void TapScan(int cell)
        {
            if(ended || GameplayPaused) return;
            var tile = scanTiles[cell];
            bool correct = scanValues[cell]==scanNext;
            score = Mathf.Max(0,score+(correct?10:-10));
            status.text = score.ToString();
            // Visual feedback never locks the tile or delays the next tap.
            tile.releaseUntil = correct && scanNext<scanValues.Length ? gameplayTime+.1f : 0;
            tile.errorUntil = correct ? 0 : gameplayTime+.21f;
            PaintScan(tile);
            PlayGameSound(correct?"pop":"shatter",.42f);
            if(!correct) return;
            scanNext++;
            if(scanNext<=scanValues.Length) return;

            scanTimeMs = Mathf.Max(1,Mathf.FloorToInt(gameplayTime*1000));
            scanClock.text = FormatRunTime(scanTimeMs);
            string timeKey = ScanTimeKey(level.columns);
            if(scanTimeMs<PlayerPrefs.GetInt(timeKey,int.MaxValue))
            {
                PlayerPrefs.SetInt(timeKey,scanTimeMs);
                PlayerPrefs.Save();
                scanTimeBest.text = "Best " + FormatRunTime(scanTimeMs);
            }
            score = ScanScore(score,level.seconds,gameplayTime);
            Finish("Table complete",won:true);
        }
    }
}
