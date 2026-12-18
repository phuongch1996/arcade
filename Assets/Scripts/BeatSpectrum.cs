using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BeatSpectrum : MaskableGraphic
    {
        private const int Bands=48;
        private readonly float[] heights=new float[Bands];
        private byte[] frames;
        private float progress;

        public void Load(string track)
        {
            raycastTarget=false;
            frames=Resources.Load<TextAsset>("ArcadeArt/Audio/Spectrum/"+track)?.bytes;
        }

        public void Seek(float seconds,float length)
        {
            progress=Mathf.Clamp01(seconds/Mathf.Max(.001f,length));
            if(frames!=null && frames.Length>=Bands)
            {
                float pos=Mathf.Clamp(seconds*30,0,frames.Length/Bands-1);
                int frame=(int)pos, start=frame*Bands, next=Mathf.Min(start+Bands,frames.Length-Bands);
                for(int i=0;i<Bands;i++)
                    heights[i]=Mathf.Lerp(frames[start+i],frames[next+i],pos-frame)/255f;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=rectTransform.rect;
            var tint=Color.Lerp(new Color32(232,97,160,255),new Color32(255,170,71,255),progress);
            float y=rect.yMin+26;
            for(int i=0;i<Bands;i++)
            {
                float x=rect.xMin+rect.width*i/(Bands-1);
                mesh.AddVert(new Vector2(x,y),tint,Vector2.zero);
                mesh.AddVert(new Vector2(x,y+3+heights[i]*(rect.height-30)),tint,Vector2.one);
                int n=2*i;
                if(i==0)continue;
                mesh.AddTriangle(n-2,n-1,n);
                mesh.AddTriangle(n,n-1,n+1);
            }
            int k=mesh.currentVertCount;
            float right=rect.xMin+rect.width*progress;
            mesh.AddVert(new Vector2(rect.xMin,rect.yMin),tint,Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin,y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(right,y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(right,rect.yMin),tint,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
        }
    }
}
