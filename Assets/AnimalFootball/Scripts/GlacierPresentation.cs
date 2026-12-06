using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace AnimalFootball
{
    // Pooled meshes and lines: no per-frame spawning, no new textures in the initial download.
    public sealed class GlacierPresentation:MonoBehaviour
    {
        ArenaController arena;GameObject root;SpriteRenderer floor;Texture2D texture;Sprite artwork;Material material;Mesh crystalMesh;
        readonly GlacierIceView[] ponds=new GlacierIceView[4];
        readonly SpriteRenderer[] warnings=new SpriteRenderer[3],shadows=new SpriteRenderer[3],bursts=new SpriteRenderer[3];
        readonly Transform[] crystals=new Transform[3];readonly LineRenderer[] trails=new LineRenderer[3];
        readonly Transform[,] shards=new Transform[3,12];
        readonly SpriteRenderer[] flashes=new SpriteRenderer[3];readonly SpriteRenderer[,] mist=new SpriteRenderer[3,5];
        readonly Transform[] outlines=new Transform[3];readonly LineRenderer[] warningArcs=new LineRenderer[3];
        readonly LineRenderer[,] speedLines=new LineRenderer[3,2],fractures=new LineRenderer[3,5];int heard;float lastClock=-1;bool attempted;
        public bool IsPreparing{get;private set;}
        public bool ArtworkLoaded=>artwork!=null;
        public Sprite PreviewArtwork=>artwork;
        void Start(){
            arena=GetComponent<ArenaController>();root=new GameObject("Glacier map presentation");root.transform.SetParent(arena.effectsRoot,false);
            material=new Material(arena.spriteMaterial);material.mainTexture=Texture2D.whiteTexture;
            floor=Make("Snow arena illustration",arena.circleSprite,-100);floor.color=new Color(.73f,.9f,.94f);Size(floor,40,30);
            BuildField();for(int i=0;i<4;i++)ponds[i]=new GlacierIceView(root.transform,material);crystalMesh=Crystal();
            for(int i=0;i<3;i++){
                warnings[i]=Make("Icicle landing warning",arena.ringSprite,9);shadows[i]=Make("Icicle shadow",arena.circleSprite,8);bursts[i]=Make("Ice shatter shockwave",arena.ringSprite,45);
                crystals[i]=MeshObject("Falling icicle",1200);trails[i]=Line("Icicle falling trail",.075f,1199,new Color(.85f,1,1,.7f));
                outlines[i]=MeshObject("Icicle dark edge",1199);var outlineColor=new MaterialPropertyBlock();outlineColor.SetColor("_Color",new Color(.12f,.38f,.57f,.8f));outlines[i].GetComponent<MeshRenderer>().SetPropertyBlock(outlineColor);
                flashes[i]=Make("Brief ice impact flash",arena.circleSprite,46);warningArcs[i]=Line("Landing countdown arc",.055f,10,new Color(1,.91f,.62f,.95f));
                for(int k=0;k<2;k++)speedLines[i,k]=Line("Falling air streak",.035f,1198,new Color(.8f,.97f,1,.75f));
                for(int k=0;k<5;k++){mist[i,k]=Make("Powder snow puff",arena.circleSprite,44);fractures[i,k]=Line("Ice impact crack",.025f,43,new Color(.86f,1,1,.85f));}
                for(int k=0;k<12;k++)shards[i,k]=MeshObject("Ice fragment",70);
            }
            arena.network.Received+=Receive;Render();
        }
        void Receive(NetworkEnvelope e){if(e.type=="prepare")Prepare(e.mapId);}
        public void Prepare(string id){if(id!="glacier"||root==null||IsPreparing||ArtworkLoaded)return;attempted=true;StartCoroutine(Load());}
        IEnumerator Load(){IsPreparing=true;using(var request=UnityWebRequestTexture.GetTexture(Application.streamingAssetsPath+"/Maps/glacier-pitch-v1.png",true)){
            request.timeout=8;yield return request.SendWebRequest();if(request.result==UnityWebRequest.Result.Success){texture=DownloadHandlerTexture.GetContent(request);texture.wrapMode=TextureWrapMode.Clamp;artwork=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);floor.sprite=artwork;floor.color=Color.white;Size(floor,28,15.2f);}
        }IsPreparing=false;}
        SpriteRenderer Make(string name,Sprite s,int order){var go=new GameObject(name);go.transform.SetParent(root.transform,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=s;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;return r;}
        static void Size(SpriteRenderer r,float w,float h=0){r.transform.localScale=new Vector3(w/r.sprite.bounds.size.x,(h>0?h:w)/r.sprite.bounds.size.y,1);}
        LineRenderer Line(string name,float width,int order,Color c){var go=new GameObject(name);go.transform.SetParent(root.transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=false;l.startWidth=l.endWidth=width;l.startColor=l.endColor=c;l.numCapVertices=3;l.numCornerVertices=3;l.sortingOrder=order;return l;}
        void Path(Color c,float width,int order,params Vector2[] points){var l=Line("Ice field detail",width,order,c);l.positionCount=points.Length;for(int i=0;i<points.Length;i++)l.SetPosition(i,ArenaSimulation.World(points[i].x,points[i].y));}
        void BuildField(){var c=new Color(.16f,.42f,.58f,.65f);
            Path(c,.065f,-70,new Vector2(80,55),new Vector2(1320,55),new Vector2(1320,705),new Vector2(80,705),new Vector2(80,55));Path(c,.065f,-70,new Vector2(700,55),new Vector2(700,705));
            Path(c,.065f,-70,new Vector2(80,170),new Vector2(220,170),new Vector2(220,590),new Vector2(80,590));Path(c,.065f,-70,new Vector2(1320,170),new Vector2(1180,170),new Vector2(1180,590),new Vector2(1320,590));
            var circle=new Vector2[65];for(int i=0;i<65;i++)circle[i]=new Vector2(700+150*Mathf.Cos(i*Mathf.PI/32),380+150*Mathf.Sin(i*Mathf.PI/32));Path(c,.065f,-70,circle);
        }
        Mesh Crystal(){var m=new Mesh{name="Faceted tapered icicle"};
            m.vertices=new[]{new Vector3(0,-.9f,0),new Vector3(-.16f,-.14f,0),new Vector3(-.32f,.52f,0),new Vector3(-.2f,.83f,0),new Vector3(.03f,1,0),new Vector3(.29f,.68f,0),new Vector3(.22f,.27f,0),new Vector3(.12f,-.25f,0),new Vector3(.015f,.4f,0)};
            var tris=new int[24];for(int k=0;k<8;k++){tris[k*3]=k;tris[k*3+1]=(k+1)%8;tris[k*3+2]=8;}m.triangles=tris;
            m.colors=new[]{new Color(.82f,.99f,1),new Color(.3f,.73f,.9f),new Color(.16f,.52f,.76f),new Color(.42f,.81f,.94f),Color.white,new Color(.83f,.98f,1),new Color(.63f,.91f,.99f),new Color(.79f,.98f,1),new Color(.93f,1,1)};m.uv=new Vector2[9];m.RecalculateBounds();return m;
        }
        Transform MeshObject(string name,int order){var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=crystalMesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.sortingOrder=order;return go.transform;}
        void LateUpdate(){if(arena!=null)Render();}
        public void Render(){var g=arena.Match;bool active=arena.InMatch&&g!=null&&g.mapId=="glacier";root.SetActive(active);if(!active)return;if(!attempted)Prepare("glacier");
            for(int k=0;k<4;k++)ponds[k].Present(g.glacierIce!=null&&k<g.glacierIce.Count?g.glacierIce[k]:null,g.clock);
            bool playing=g.phase=="playing"&&g.goalDelay<=0&&g.kickoff<=0;
            for(int n=0;n<3;n++){bool show=playing&&n<g.icicles.Count;warnings[n].enabled=shadows[n].enabled=bursts[n].enabled=show;crystals[n].gameObject.SetActive(show);trails[n].enabled=show;outlines[n].gameObject.SetActive(show);warningArcs[n].enabled=flashes[n].enabled=show;
                for(int k=0;k<2;k++)speedLines[n,k].enabled=show;for(int k=0;k<5;k++)mist[n,k].enabled=fractures[n,k].enabled=show;
                for(int k=0;k<12;k++)shards[n,k].gameObject.SetActive(show);if(!show)continue;
                var i=g.icicles[n];float age=i.age;var ground=ArenaSimulation.World(i.x,i.y);float fall=Mathf.Clamp01((age-.9f)/.5f),burst=Mathf.Clamp01((age-1.4f)/.7f);
                warnings[n].enabled=age<1.4f;warnings[n].transform.position=ground;Size(warnings[n],2.56f);warnings[n].color=new Color(1,.3f,.12f,.8f+.15f*Mathf.Sin(age*18));
                warningArcs[n].enabled=age<1.4f;warningArcs[n].positionCount=33;for(int k=0;k<=32;k++){float angle=-Mathf.PI/2+Mathf.Clamp01(age/1.4f)*k*Mathf.PI/16;warningArcs[n].SetPosition(k,ground+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*1.28f);}
                shadows[n].enabled=age<1.4f;shadows[n].transform.position=ground;Size(shadows[n],.6f+fall*.6f,.25f+fall*.3f);shadows[n].color=new Color(.05f,.2f,.4f,.25f);
                crystals[n].gameObject.SetActive(age>=.9f&&age<1.4f);crystals[n].position=ground+Vector3.up*(1.125f+(9-ground.y)*(1-fall*fall*fall));crystals[n].localScale=new Vector3(1.25f,1.25f,1);crystals[n].localRotation=Quaternion.Euler(0,0,Mathf.Sin(age*33+n)*2*(1-fall));
                outlines[n].gameObject.SetActive(age>=.9f&&age<1.4f);outlines[n].position=crystals[n].position;outlines[n].rotation=crystals[n].rotation;outlines[n].localScale=new Vector3(1.37f,1.28f,1);
                trails[n].enabled=age>=.9f&&age<1.4f;trails[n].positionCount=2;trails[n].SetPosition(0,crystals[n].position+Vector3.up*1.1f);trails[n].SetPosition(1,crystals[n].position+Vector3.up*(2+fall*2));trails[n].startWidth=.12f;trails[n].endWidth=.01f;
                for(int k=0;k<2;k++){var l=speedLines[n,k];l.enabled=age>=.96f&&age<1.4f;l.positionCount=2;var offset=new Vector3(k==0?-.55f:.55f,.5f+k*.5f,0);l.SetPosition(0,crystals[n].position+offset);l.SetPosition(1,crystals[n].position+offset+Vector3.up*(1+fall*2));}
                bursts[n].enabled=age>=1.4f;bursts[n].transform.position=ground;Size(bursts[n],.8f+Mathf.Sqrt(burst)*3.2f);bursts[n].color=new Color(.8f,1,1,(1-burst)*.85f);
                flashes[n].enabled=age>=1.4f&&burst<.22f;flashes[n].transform.position=ground;Size(flashes[n],.6f+burst*9,.4f+burst*6);flashes[n].color=new Color(.92f,1,1,Mathf.Clamp01(1-burst/.22f)*.9f);
                for(int k=0;k<5;k++){
                    float angle=k*Mathf.PI*2/5+n;var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.55f,0);
                    var puff=mist[n,k];puff.enabled=age>=1.4f;puff.transform.position=ground+dir*burst*1.6f;Size(puff,.25f+burst*.85f,.2f+burst*.55f);puff.color=new Color(.8f,.95f,1,(1-burst)*.25f);
                    var crack=fractures[n,k];crack.enabled=age>=1.4f;crack.positionCount=3;crack.SetPosition(0,ground+dir*.12f);crack.SetPosition(1,ground+dir*.48f+new Vector3(.09f,-.05f,0));crack.SetPosition(2,ground+dir*(.75f+k*.045f));crack.startColor=crack.endColor=new Color(.9f,1,1,(1-burst)*.8f);
                }
                for(int k=0;k<12;k++){var s=shards[n,k];s.gameObject.SetActive(age>=1.4f);float angle=k*Mathf.PI/6+n*.7f,travel=Mathf.Pow(burst,.65f)*(1.1f+(k%3)*.45f);var offset=new Vector3(Mathf.Cos(angle)*travel,Mathf.Sin(angle)*travel*.55f+Mathf.Abs(Mathf.Sin(burst*Mathf.PI*1.5f))*(.35f+(k%3)*.16f)*(1-burst),0);s.position=ground+offset;s.localScale=new Vector3(.22f,.16f+(k%3)*.06f,1)*Mathf.Clamp01((1-burst)*1.7f);s.localRotation=Quaternion.Euler(0,0,k*71+burst*(k%2==0?350:-280));}

            }
            if(g.clock<lastClock)heard=0;lastClock=g.clock;foreach(var e in g.effects)if(e.id>heard&&(e.type=="icicle_hit"||e.type=="icicle_stun")){heard=e.id;if(e.type=="icicle_hit")UISound.Cue("ice");else if(e.side==arena.LocalSide)arena.GetComponent<ArenaFeel>()?.Impact(true,.09f,55);}
        }
        void OnDestroy(){foreach(var p in ponds)p?.Dispose();if(arena!=null)arena.network.Received-=Receive;if(root!=null)Destroy(root);if(material!=null)Destroy(material);if(crystalMesh!=null)Destroy(crystalMesh);if(artwork!=null)Destroy(artwork);if(texture!=null)Destroy(texture);}
    }
}
