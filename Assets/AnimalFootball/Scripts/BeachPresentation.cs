using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace AnimalFootball
{
    public sealed class BeachPresentation:MonoBehaviour
    {
        ArenaController arena;GameObject root;SpriteRenderer floor;Texture2D texture;Sprite artwork;Material material;bool attempted;int heard,heardWave;float lastClock=-1;
        readonly WaterRibbon[] shores=new WaterRibbon[2],surfs=new WaterRibbon[2];readonly Transform[] waveRoots=new Transform[2],crabRoots=new Transform[3];
        readonly LineRenderer[] lanes=new LineRenderer[2];readonly LineRenderer[,] arrows=new LineRenderer[2,3],streaks=new LineRenderer[2,6],legs=new LineRenderer[3,6],claws=new LineRenderer[3,2];
        readonly Transform[,] pincers=new Transform[3,2],eyes=new Transform[3,2];
        readonly SpriteRenderer[] crabMarks=new SpriteRenderer[3],hits=new SpriteRenderer[10];readonly Transform[] crabBodies=new Transform[3];
        public bool IsPreparing{get;private set;}public bool ArtworkLoaded=>artwork!=null;
        public Sprite PreviewArtwork=>artwork;
        void Start(){arena=GetComponent<ArenaController>();root=new GameObject("Beach map presentation");root.transform.SetParent(arena.effectsRoot,false);material=new Material(arena.spriteMaterial);material.mainTexture=Texture2D.whiteTexture;
            floor=Make(root.transform,"Illustrated sandy pitch",arena.circleSprite,-100);floor.color=new Color(1,.87f,.57f);Size(floor,40,30);BuildField();
            for(int i=0;i<2;i++){shores[i]=new WaterRibbon(root.transform,material,-85);waveRoots[i]=new GameObject("Sweeping stream").transform;waveRoots[i].SetParent(root.transform,false);surfs[i]=new WaterRibbon(waveRoots[i],material,7);lanes[i]=Line(root.transform,"Stream path warning",5.8f,-60,new Color(.12f,.65f,.9f,.1f));
                for(int k=0;k<3;k++)arrows[i,k]=Line(root.transform,"Downstream warning arrow",.055f,8,new Color(.12f,.5f,.7f,.65f));for(int k=0;k<6;k++)streaks[i,k]=Line(waveRoots[i],"Flowing whitewater",.035f,9,new Color(.87f,1,1,.55f));}
            for(int i=0;i<3;i++)BuildCrab(i);for(int i=0;i<10;i++)hits[i]=Make(root.transform,"Crab hit spark",arena.ringSprite,65);
            arena.network.Received+=Receive;Render();
        }
        void Receive(NetworkEnvelope e){if(e.type=="prepare")Prepare(e.mapId);}
        public void Prepare(string id){if(id!="beach"||root==null||IsPreparing||ArtworkLoaded)return;attempted=true;StartCoroutine(Load());}
        IEnumerator Load(){IsPreparing=true;using(var request=UnityWebRequestTexture.GetTexture(Application.streamingAssetsPath+"/Maps/beach-pitch-v1.png",true)){request.timeout=8;yield return request.SendWebRequest();if(request.result==UnityWebRequest.Result.Success){texture=DownloadHandlerTexture.GetContent(request);texture.wrapMode=TextureWrapMode.Clamp;artwork=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);floor.sprite=artwork;floor.color=Color.white;Size(floor,28,15.2f);}}IsPreparing=false;}
        SpriteRenderer Make(Transform parent,string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(parent,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;return r;}
        static void Size(SpriteRenderer r,float w,float h=0){r.transform.localScale=new Vector3(w/r.sprite.bounds.size.x,(h>0?h:w)/r.sprite.bounds.size.y,1);}
        LineRenderer Line(Transform parent,string name,float width,int order,Color c){var go=new GameObject(name);go.transform.SetParent(parent,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=false;l.startWidth=l.endWidth=width;l.startColor=l.endColor=c;l.numCapVertices=4;l.numCornerVertices=4;l.sortingOrder=order;return l;}
        void Path(params Vector2[] points){var l=Line(root.transform,"Sand court line",.065f,-70,new Color(.63f,.43f,.25f,.75f));l.positionCount=points.Length;for(int k=0;k<points.Length;k++)l.SetPosition(k,ArenaSimulation.World(points[k].x,points[k].y));}
        void BuildField(){Path(new Vector2(80,55),new Vector2(1320,55),new Vector2(1320,705),new Vector2(80,705),new Vector2(80,55));Path(new Vector2(700,55),new Vector2(700,705));Path(new Vector2(80,170),new Vector2(220,170),new Vector2(220,590),new Vector2(80,590));Path(new Vector2(1320,170),new Vector2(1180,170),new Vector2(1180,590),new Vector2(1320,590));var circle=new Vector2[65];for(int k=0;k<=64;k++)circle[k]=new Vector2(700+150*Mathf.Cos(k*Mathf.PI/32),380+150*Mathf.Sin(k*Mathf.PI/32));Path(circle);}
        void Dot(Transform parent,string name,float x,float y,float w,float h,Color c,int order){var r=Make(parent,name,arena.circleSprite,order);r.transform.localPosition=new Vector3(x,y,0);Size(r,w,h);r.color=c;}
        void BuildCrab(int i){
            crabRoots[i]=new GameObject("Wandering flower crab").transform;crabRoots[i].SetParent(root.transform,false);
            crabBodies[i]=new GameObject("Scuttling body").transform;crabBodies[i].SetParent(crabRoots[i],false);var body=crabBodies[i];
            var ink=new Color(.43f,.21f,.16f);var coral=new Color(.96f,.34f,.22f);
            Dot(crabRoots[i],"Soft sand shadow",0,-.18f,1.36f,.4f,new Color(.38f,.22f,.08f,.18f),19);
            crabMarks[i]=Make(crabRoots[i],"Crab emerging warning",arena.ringSprite,20);Size(crabMarks[i],2.1f);
            Dot(body,"Shell silhouette",0,0,1.18f,.79f,ink,34);
            Dot(body,"Shell lower shade",0,.015f,1.08f,.69f,new Color(.78f,.22f,.16f),35);
            Dot(body,"Rounded coral carapace",0,.09f,1.04f,.56f,coral,36);
            Dot(body,"Warm shell crown",-.05f,.17f,.85f,.35f,new Color(1,.52f,.31f),37);
            Dot(body,"Shell glint",-.25f,.24f,.29f,.095f,new Color(1,.77f,.49f),38);
            for(int j=0;j<5;j++)Dot(body,"Carapace freckles",-.32f+j*.16f,.08f+Mathf.Sin(j*2)*.065f,.055f,.035f,new Color(.86f,.28f,.18f),38);
            Dot(body,"Cream belly",0,-.23f,.61f,.13f,new Color(1,.7f,.43f),37);
            var smile=Line(body,"Tiny smile",.028f,39,ink);smile.positionCount=5;for(int j=0;j<5;j++)smile.SetPosition(j,new Vector3((j-2)*.035f,-.08f-.035f*Mathf.Sin(j*Mathf.PI/4),0));
            for(int k=0;k<6;k++)legs[i,k]=Line(body,"Articulated walking leg",.085f,33,coral);
            for(int k=0;k<2;k++){
                float side=k==0?-1:1;
                eyes[i,k]=new GameObject("Curious eye stalk").transform;eyes[i,k].SetParent(body,false);eyes[i,k].localPosition=new Vector3(side*.25f,.27f,0);var eye=eyes[i,k];
                var stalk=Line(eye,"Eye stalk",.075f,36,ink);stalk.positionCount=2;stalk.SetPosition(0,Vector3.zero);stalk.SetPosition(1,new Vector3(side*.025f,.24f,0));
                Dot(eye,"Eye outline",side*.025f,.25f,.225f,.26f,ink,37);Dot(eye,"Ivory eye",side*.025f,.265f,.18f,.215f,new Color(1,.98f,.86f),38);
                Dot(eye,"Looking pupil",side*.025f+.026f,.275f,.075f,.115f,ink,39);Dot(eye,"Eye sparkle",side*.025f+.012f,.3f,.026f,.035f,Color.white,40);
                Dot(body,"Blush",side*.34f,-.035f,.13f,.065f,new Color(1,.62f,.43f),39);
                pincers[i,k]=new GameObject("Swinging claw").transform;pincers[i,k].SetParent(body,false);var claw=pincers[i,k];claw.localPosition=new Vector3(side*.64f,.23f,0);
                var arm=Line(claw,"Claw arm",.12f,33,coral);arm.positionCount=3;arm.SetPosition(0,new Vector3(-side*.2f,-.15f,0));arm.SetPosition(1,new Vector3(side*.07f,-.08f,0));arm.SetPosition(2,new Vector3(0,.14f,0));
                Dot(claw,"Claw outline",0,.21f,.43f,.48f,ink,35);Dot(claw,"Claw cushion",0,.23f,.35f,.39f,coral,36);Dot(claw,"Claw highlight",-.055f,.29f,.16f,.15f,new Color(1,.58f,.34f),37);
                claws[i,k]=Line(claw,"Opening pincer fingers",.12f,38,new Color(1,.48f,.29f));
            }
        }
        void LateUpdate(){if(arena!=null)Render();}
        public void Render(){var g=arena.Match;bool active=arena.InMatch&&g!=null&&g.mapId=="beach";root.SetActive(active);if(!active)return;if(!attempted)Prepare("beach");
            shores[0].Draw(28,6.72f,8.5f,g.clock,.1f,false);shores[1].Draw(28,-6.72f,-8.5f,g.clock+1.3f,.1f,false);
            bool playing=g.phase=="playing"&&g.goalDelay<=0&&g.kickoff<=0;
            if(g.clock<lastClock){heard=heardWave=0;}lastClock=g.clock;
            for(int n=0;n<2;n++){bool show=playing&&n<g.surfWaves.Count;waveRoots[n].gameObject.SetActive(show);lanes[n].enabled=show;for(int k=0;k<3;k++)arrows[n,k].enabled=show;if(!show)continue;var w=g.surfWaves[n];bool warn=w.age<1.1f;lanes[n].enabled=warn;lanes[n].startWidth=lanes[n].endWidth=w.width/50;lanes[n].positionCount=2;lanes[n].SetPosition(0,ArenaSimulation.World(w.x,55));lanes[n].SetPosition(1,ArenaSimulation.World(w.x,705));
                for(int k=0;k<3;k++){var l=arrows[n,k];l.enabled=warn;l.positionCount=3;float y=160+k*180+Mathf.Sin(w.age*8)*8;l.SetPosition(0,ArenaSimulation.World(w.x-22,y-18));l.SetPosition(1,ArenaSimulation.World(w.x,y));l.SetPosition(2,ArenaSimulation.World(w.x+22,y-18));}
                waveRoots[n].gameObject.SetActive(!warn);if(warn)continue;waveRoots[n].localPosition=ArenaSimulation.World(w.x,w.y);surfs[n].Draw(w.width/50,-.5f,3.7f,g.clock,.23f,true);
                for(int k=0;k<6;k++){var l=streaks[n,k];float x=(k-2.5f)*w.width/300+Mathf.Sin(g.clock*4+k)*.06f,t=Mathf.Repeat(w.age*3+k*.45f,2.6f);l.positionCount=3;l.SetPosition(0,new Vector3(x,t,0));l.SetPosition(1,new Vector3(x+.08f,t+.35f,0));l.SetPosition(2,new Vector3(x+.04f,t+.7f,0));}
                if(w.id>heardWave){heardWave=w.id;UISound.Cue("surf_wave");}
            }
            for(int n=0;n<3;n++){bool show=playing&&n<g.crabs.Count;crabRoots[n].gameObject.SetActive(show);if(!show)continue;var c=g.crabs[n];crabRoots[n].localPosition=ArenaSimulation.World(c.x,c.y);float grow=Mathf.SmoothStep(0,1,Mathf.Clamp01(c.age/1.2f))*Mathf.Clamp01((20-c.age)/.5f);float move=Mathf.Clamp01(new Vector2(c.vx,c.vy).magnitude/135),phase=c.age*16+n*2;
                crabBodies[n].localScale=new Vector3(1+Mathf.Sin(phase*2)*.025f*move,1-Mathf.Sin(phase*2)*.025f*move,1)*grow;
                crabBodies[n].localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(phase))*.055f*move,0);
                crabBodies[n].localRotation=Quaternion.Euler(0,0,-c.vx*.035f+Mathf.Sin(phase)*2*move);crabMarks[n].enabled=c.age<1.2f;crabMarks[n].color=new Color(1,.51f,.2f,.35f+.2f*Mathf.Sin(c.age*15));
                for(int k=0;k<6;k++){float side=k<3?-1:1,row=k%3,cycle=phase+row*2.1f+(side<0?Mathf.PI:0),stride=Mathf.Cos(cycle)*.13f*move,lift=Mathf.Max(0,Mathf.Sin(cycle))*.15f*move;var l=legs[n,k];l.positionCount=4;
                    l.SetPosition(0,new Vector3(side*.4f,.12f-row*.16f,0));l.SetPosition(1,new Vector3(side*.64f,.18f-row*.23f+stride,0));l.SetPosition(2,new Vector3(side*(.83f-lift),-.02f-row*.22f+stride,0));l.SetPosition(3,new Vector3(side*(.92f-lift),-.13f-row*.22f+stride,0));}
                for(int k=0;k<2;k++){float side=k==0?-1:1,open=.095f+.045f*Mathf.Sin(c.age*4+k*2);pincers[n,k].localRotation=Quaternion.Euler(0,0,side*(9+Mathf.Sin(phase*.5f+k*2)*12*move));eyes[n,k].localRotation=Quaternion.Euler(0,0,Mathf.Sin(c.age*2+k)*5-c.vx*.025f);
                    var l=claws[n,k];l.positionCount=3;l.SetPosition(0,new Vector3(-open,.57f,0));l.SetPosition(1,new Vector3(0,.34f,0));l.SetPosition(2,new Vector3(open,.57f,0));}

            }
            int count=0;foreach(var e in g.effects)if(e.type=="crab_hit"){if(count<hits.Length){var r=hits[count++];r.enabled=playing;r.transform.localPosition=ArenaSimulation.World(e.x,e.y);Size(r,.5f+(1-e.life/.45f)*1.9f);r.color=new Color(1,.68f,.32f,Mathf.Clamp01(e.life*2));}if(e.id>heard){heard=e.id;UISound.Cue("crab_hit");if(e.side==arena.LocalSide)arena.GetComponent<ArenaFeel>()?.Impact(true,.08f,45);}}for(int k=count;k<hits.Length;k++)hits[k].enabled=false;
        }
        void OnDestroy(){if(arena!=null)arena.network.Received-=Receive;foreach(var w in shores)w?.Dispose();foreach(var w in surfs)w?.Dispose();if(root!=null)Destroy(root);if(material!=null)Destroy(material);if(artwork!=null)Destroy(artwork);if(texture!=null)Destroy(texture);}
        sealed class WaterRibbon
        {
            const int Columns=128,Rows=12;
            readonly Mesh mesh;readonly Vector3[] vertices=new Vector3[(Columns+1)*(Rows+1)];readonly Color[] colors=new Color[(Columns+1)*(Rows+1)];readonly LineRenderer foam,inner;readonly GameObject go;
            readonly Transform[] droplets=new Transform[36];readonly SpriteRenderer[] spray=new SpriteRenderer[36];
            public WaterRibbon(Transform parent,Material material,int order){
                go=new GameObject("Curving wave surface");go.transform.SetParent(parent,false);mesh=new Mesh{name="Pooled feathered wave"};mesh.MarkDynamic();go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.sortingOrder=order;
                var triangles=new int[Columns*Rows*6];int n=0;for(int row=0;row<Rows;row++)for(int k=0;k<Columns;k++){int a=row*(Columns+1)+k;triangles[n++]=a;triangles[n++]=a+Columns+1;triangles[n++]=a+1;triangles[n++]=a+1;triangles[n++]=a+Columns+1;triangles[n++]=a+Columns+2;}mesh.vertices=vertices;mesh.triangles=triangles;mesh.uv=new Vector2[vertices.Length];
                LineRenderer Make(string name,float width,float alpha){var g=new GameObject(name);g.transform.SetParent(parent,false);var l=g.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=false;l.positionCount=Columns+1;l.startWidth=l.endWidth=width;l.startColor=l.endColor=new Color(.94f,1,.98f,alpha);l.sortingOrder=order+1;l.numCornerVertices=3;l.numCapVertices=3;return l;}
                foam=Make("Curling white crest",.115f,.95f);inner=Make("Broken inner foam",.06f,.6f);
                var arena=Object.FindFirstObjectByType<ArenaController>();for(int k=0;k<spray.Length;k++){var g=new GameObject("Pooled foam spray");g.transform.SetParent(parent,false);droplets[k]=g.transform;var sr=g.AddComponent<SpriteRenderer>();sr.sprite=arena.circleSprite;sr.sharedMaterial=arena.spriteMaterial;sr.sortingOrder=order+2;spray[k]=sr;}
            }
            float Crest(float x,float clock,float amplitude)=>Mathf.Sin(x*2.7f+clock*2.2f)*amplitude+Mathf.Sin(x*6.1f-clock*3)*amplitude*.35f;
            public void Draw(float width,float edge,float back,float clock,float amplitude,bool transparent){
                float sign=back>edge?1:-1;
                for(int row=0;row<=Rows;row++){float t=row/(float)Rows;for(int k=0;k<=Columns;k++){
                    float u=k/(float)Columns,x=(u-.5f)*width;
                    // Rounded shoulders and zero-alpha tail remove the rectangular sheet silhouette.
                    float shoulder=transparent?Mathf.Pow(Mathf.Abs(u*2-1),4)*.65f:0;
                    float front=edge+Crest(x,clock,amplitude)+sign*shoulder;
                    float y=Mathf.Lerp(front,back+Mathf.Sin(x*2-clock*2)*.35f,t);
                    float lateral=transparent?Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*12):1;
                    float alpha=transparent?lateral*Mathf.Pow(1-t,1.8f)*.66f:1;
                    int idx=row*(Columns+1)+k;vertices[idx]=new Vector3(x+(transparent?Mathf.Sin(t*5+clock*2)*.09f*Mathf.Sin(t*Mathf.PI):0),y,0);
                    var col=Color.Lerp(new Color(.57f,.95f,.95f),new Color(.06f,.65f,.78f),Mathf.Min(1,t*3));col.a=alpha;colors[idx]=col;
                    if(row==0){foam.SetPosition(k,new Vector3(x,front,0));inner.SetPosition(k,new Vector3(x,front+sign*(.21f+Mathf.Sin(x*4-clock*4)*.08f),0));}
                }}
                if(transparent){foam.widthCurve=WaveWidth;inner.widthCurve=WaveWidth;foam.widthMultiplier=.12f;inner.widthMultiplier=.055f;}
                mesh.vertices=vertices;mesh.colors=colors;mesh.RecalculateBounds();
                for(int k=0;k<spray.Length;k++){
                    float u=(k+.5f)/spray.Length,x=(u-.5f)*width,life=Mathf.Repeat(clock*(.7f+(k%4)*.09f)+k*.618f,1),spread=Mathf.Sin(k*12.7f)*.2f;
                    float front=edge+Crest(x,clock,amplitude)+(transparent?Mathf.Pow(Mathf.Abs(u*2-1),4)*.65f*sign:0);
                    float y=front-sign*(life*.52f+Mathf.Sin(life*Mathf.PI)*.22f);
                    droplets[k].localPosition=new Vector3(x+spread*life,y,0);float size=(.045f+(k%5)*.018f)*(1-life*.6f);droplets[k].localScale=new Vector3(size,size*(1+Mathf.Sin(life*Mathf.PI)*.7f),1)/spray[k].sprite.bounds.size.x;
                    spray[k].color=new Color(.94f,1,1,(1-life)*.85f*(transparent?Mathf.Sin(u*Mathf.PI):1));
                }
            }
            static readonly AnimationCurve WaveWidth=new AnimationCurve(new Keyframe(0,0),new Keyframe(.12f,1),new Keyframe(.5f,1.3f),new Keyframe(.88f,1),new Keyframe(1,0));
            public void Dispose(){Object.Destroy(mesh);Object.Destroy(go);}
        }
    }
}

