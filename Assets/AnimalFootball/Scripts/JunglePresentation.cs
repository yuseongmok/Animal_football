using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class JunglePresentation : MonoBehaviour
    {
        ArenaController arena;GameObject root,lines;SpriteRenderer original,floor;Camera sceneCamera;Color normalBackground;
        readonly SpriteRenderer[] spiders=new SpriteRenderer[4],webMarks=new SpriteRenderer[4],peels=new SpriteRenderer[6],peelMarks=new SpriteRenderer[6],shadows=new SpriteRenderer[6];
        readonly ThinSilkWeb[] webs=new ThinSilkWeb[4];Mesh silkMesh;Material silkMaterial;
        readonly LineRenderer[] threads=new LineRenderer[4];
        readonly List<Texture2D> textures=new List<Texture2D>();readonly List<Sprite> sprites=new List<Sprite>();
        Sprite spiderArt,webArt,peelArt;Text mapLabel;GameObject labelPlate;int loading,heard;bool attempted;float lastClock=-1;
        public bool IsPreparing=>loading>0;
        public Sprite PreviewArtwork=>floor!=null?floor.sprite:null;
        public bool ArtworkLoaded=>floor!=null&&floor.sprite!=null&&spiderArt!=null;
        void Start()
        {
            arena=GetComponent<ArenaController>();sceneCamera=Camera.main;normalBackground=sceneCamera.backgroundColor;original=GameObject.Find("Grass and field markings").GetComponent<SpriteRenderer>();
            root=new GameObject("Jungle map presentation");root.transform.SetParent(arena.effectsRoot,false);
            floor=Make("Illustrated jungle floor",null,-100);
            floor.color=new Color(.88f,.96f,.87f);
            lines=new GameObject("Jungle field lines");lines.transform.SetParent(root.transform,false);BuildLines();
            peelArt=Resources.Load<Sprite>("Monkey/peel");
            silkMesh=ThinSilkWeb.CreateMesh();silkMaterial=new Material(arena.spriteMaterial);silkMaterial.mainTexture=Texture2D.whiteTexture;
            for(int i=0;i<4;i++){webs[i]=ThinSilkWeb.Create(root.transform,silkMesh,silkMaterial);webMarks[i]=Make("Spider warning",arena.ringSprite,7);spiders[i]=Make("Friendly jungle spider",arena.circleSprite,1200);threads[i]=Line(root.transform,"Descending silk",.02f,1199,new Color(1,1,.87f,.7f));}
            for(int i=0;i<6;i++){peels[i]=Make("Neutral jungle banana",peelArt,40);peelMarks[i]=Make("Banana landing warning",arena.ringSprite,6);shadows[i]=Make("Falling banana shadow",arena.circleSprite,5);}
            var plate=FlowUI.Box(arena.ui.hud.transform,"Map information",Vector2.zero,new Vector2(680,34),new Color(.04f,.18f,.12f,.7f));
            plate.anchorMin=plate.anchorMax=new Vector2(.5f,1);plate.anchoredPosition=new Vector2(0,-115);labelPlate=plate.gameObject;
            mapLabel=FlowUI.Label(plate,arena.ui,"",18,Vector2.zero,new Vector2(660,32));mapLabel.color=new Color(1,.97f,.78f);
            arena.network.Received+=Receive;Render();
        }
        void Receive(NetworkEnvelope message){if(message.type=="prepare")Prepare(message.mapId);}
        public void Prepare(string id)
        {
            if(id!="jungle"||root==null||IsPreparing||ArtworkLoaded)return;
            attempted=true;loading=2;StartCoroutine(Load("jungle-pitch-v1.png",false));StartCoroutine(Load("jungle-hazards-v1.png",true));
        }
        IEnumerator Load(string name,bool hazards)
        {
            using(var request=UnityWebRequestTexture.GetTexture(Application.streamingAssetsPath+"/Maps/"+name,true)){
                request.timeout=8;yield return request.SendWebRequest();
                if(request.result==UnityWebRequest.Result.Success){
                    var t=DownloadHandlerTexture.GetContent(request);t.wrapMode=TextureWrapMode.Clamp;textures.Add(t);
                    Sprite Slice(Rect r){var s=Sprite.Create(t,r,new Vector2(.5f,.5f),100);sprites.Add(s);return s;}
                    if(hazards){spiderArt=Slice(new Rect(0,0,t.width/2,t.height));for(int i=0;i<4;i++)spiders[i].sprite=spiderArt;}
                    else{floor.sprite=Slice(new Rect(0,0,t.width,t.height));floor.transform.localScale=new Vector3(28/floor.sprite.bounds.size.x,15.2f/floor.sprite.bounds.size.y,1);}
                }
            }loading--;
        }
        SpriteRenderer Make(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(root.transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=arena.spriteMaterial;sr.sortingOrder=order;return sr;}
        LineRenderer Line(Transform parent,string name,float width,int order,Color color){var go=new GameObject(name);go.transform.SetParent(parent,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=arena.spriteMaterial;line.useWorldSpace=false;line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.sortingOrder=order;line.numCapVertices=3;line.numCornerVertices=3;return line;}
        void FieldLine(params Vector2[] points){var l=Line(lines.transform,"Chalk marking",.065f,-80,new Color(1,.98f,.78f,.8f));l.positionCount=points.Length;for(int i=0;i<points.Length;i++)l.SetPosition(i,ArenaSimulation.World(points[i].x,points[i].y));}
        void BuildLines()
        {
            FieldLine(new Vector2(80,55),new Vector2(1320,55),new Vector2(1320,705),new Vector2(80,705),new Vector2(80,55));
            FieldLine(new Vector2(700,55),new Vector2(700,705));
            FieldLine(new Vector2(80,170),new Vector2(220,170),new Vector2(220,590),new Vector2(80,590));
            FieldLine(new Vector2(1320,170),new Vector2(1180,170),new Vector2(1180,590),new Vector2(1320,590));
            var circle=new Vector2[65];for(int i=0;i<65;i++)circle[i]=new Vector2(700+150*Mathf.Cos(i*Mathf.PI/32),380+150*Mathf.Sin(i*Mathf.PI/32));FieldLine(circle);
        }
        static void Size(SpriteRenderer sr,float width,float height=0){if(sr.sprite==null)return;sr.transform.localScale=new Vector3(width/sr.sprite.bounds.size.x,(height>0?height:width)/sr.sprite.bounds.size.y,1);}
        void LateUpdate(){if(arena!=null)Render();}
        public void Render()
        {
            var g=arena.Match;bool active=arena.InMatch&&g!=null&&g.mapId=="jungle";
            root.SetActive(active);labelPlate.SetActive(arena.InMatch&&arena.Mode!=ArenaMode.Tutorial&&arena.Mode!=ArenaMode.MotionLab);
            if(g!=null)mapLabel.text=active?"거미줄 정글 · 거미줄은 감속 / 바나나는 미끄러짐":ArenaSimulation.MapName(g.mapId);
            bool glacier=arena.InMatch&&g!=null&&g.mapId=="glacier";
            bool mushroom=arena.InMatch&&g!=null&&g.mapId=="mushroom";
            bool beach=arena.InMatch&&g!=null&&g.mapId=="beach";
            sceneCamera.backgroundColor=beach?new Color(.92f,.82f,.6f):mushroom?new Color(.46f,.58f,.37f):glacier?new Color(.64f,.85f,.93f):normalBackground;
            original.enabled=!beach&&!mushroom&&!glacier&&(!active||floor.sprite==null);original.color=active?new Color(.72f,1,.68f):Color.white;
            if(beach)mapLabel.text="꽃게 해변 · 물줄기는 아래로 / 꽃게에 부딪히면 기절해요";
            if(mushroom)mapLabel.text="통통 버섯숲 · 벽은 튕김 / 버섯을 밟으면 멀리 날아가요";
            if(glacier)mapLabel.text="빙하 경기장 · 파란 빙판은 미끄러짐 / 낙하 경고를 피하세요";
            if(!active)return;if(!attempted)Prepare("jungle");
            floor.enabled=floor.sprite!=null;lines.SetActive(floor.sprite!=null);
            bool playing=g.phase=="playing"&&g.goalDelay<=0&&g.kickoff<=0;
            // All animation follows authoritative age, so cutins freeze the environment too.
            for(int i=0;i<4;i++){
                bool show=playing&&i<g.jungleWebs.Count;spiders[i].enabled=webMarks[i].enabled=threads[i].enabled=show;if(!show){webs[i].Present(false,Vector3.zero,1,0);continue;}
                var w=g.jungleWebs[i];var ground=ArenaSimulation.World(w.x,w.y);float age=w.age;
                float spread=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-1.65f)/.35f));webs[i].Present(age>=1.65f,ground,w.r/50*spread,Mathf.Clamp01((10-age)/1.2f));
                webMarks[i].enabled=age<2;webMarks[i].transform.position=ground;Size(webMarks[i],w.r*2/50);webMarks[i].color=new Color(1,.82f,.3f,.25f+.15f*Mathf.Sin(age*12));
                bool spider=age>=.35f&&age<3.4f;spiders[i].enabled=threads[i].enabled=spider;if(!spider)continue;
                float top=8.8f,down=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.35f)/1.3f)),up=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-2.25f)/1.15f));
                float y=Mathf.Lerp(top,ground.y+.35f,down);y=Mathf.Lerp(y,top,up);
                spiders[i].transform.position=new Vector3(ground.x+Mathf.Sin(age*6)*.09f,y,0);Size(spiders[i],1.5f);
                spiders[i].transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(age*8)*8);spiders[i].color=spiderArt!=null?Color.white:new Color(.5f,.22f,.55f);
                threads[i].positionCount=2;threads[i].SetPosition(0,new Vector3(ground.x,9,0));threads[i].SetPosition(1,spiders[i].transform.position);
            }
            for(int i=0;i<6;i++){
                bool show=playing&&i<g.junglePeels.Count;peels[i].enabled=peelMarks[i].enabled=shadows[i].enabled=show;if(!show)continue;
                var b=g.junglePeels[i];float fall=Mathf.Clamp01((b.age-.35f)/.85f);var ground=ArenaSimulation.World(b.x,b.y);
                peels[i].enabled=b.age>=.35f;peels[i].transform.position=ground+Vector3.up*(6*(1-fall*fall));Size(peels[i],1.1f);
                peels[i].sortingOrder=fall<1?1250:35;peels[i].transform.localRotation=Quaternion.Euler(0,0,fall<1?fall*430:Mathf.Sin(Mathf.Clamp01((b.age-1.2f)/.2f)*Mathf.PI)*15);
                peels[i].color=new Color(1,1,1,b.age>8.4f?.5f+.5f*Mathf.Abs(Mathf.Sin(b.age*16)):1);
                peelMarks[i].transform.position=ground;Size(peelMarks[i],1.2f);peelMarks[i].color=new Color(1,.78f,.1f,b.age<1.4f?.65f:.22f);
                shadows[i].transform.position=ground;Size(shadows[i],.7f+.3f*fall,.35f);shadows[i].color=new Color(.1f,.18f,.05f,.23f);
            }
            if(g.clock<lastClock)heard=0;lastClock=g.clock;
            foreach(var e in g.effects)if(e.type=="jungle_slip"&&e.id>heard){heard=e.id;UISound.Cue("monkey_slip");if(e.side==arena.LocalSide)arena.GetComponent<ArenaFeel>()?.Impact(true,.06f,35);}
        }
        void OnDestroy(){if(sceneCamera!=null)sceneCamera.backgroundColor=normalBackground;if(arena!=null){arena.network.Received-=Receive;if(original!=null){original.enabled=true;original.color=Color.white;}}if(root!=null)Destroy(root);if(labelPlate!=null)Destroy(labelPlate);if(silkMesh!=null)Destroy(silkMesh);if(silkMaterial!=null)Destroy(silkMaterial);foreach(var s in sprites)Destroy(s);foreach(var t in textures)Destroy(t);}
    }
}
