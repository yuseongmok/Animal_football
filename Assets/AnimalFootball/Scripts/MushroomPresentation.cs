using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace AnimalFootball
{
    public sealed class MushroomPresentation:MonoBehaviour
    {
        ArenaController arena;GameObject root;SpriteRenderer floor;Texture2D texture;Sprite artwork;Material material;Mesh capMesh;
        readonly Transform[] mushrooms=new Transform[4],caps=new Transform[4];readonly SpriteRenderer[] stems=new SpriteRenderer[4],shadows=new SpriteRenderer[4],warnings=new SpriteRenderer[4],pops=new SpriteRenderer[4];
        readonly SpriteRenderer[,] spores=new SpriteRenderer[4,9];readonly SpriteRenderer[] impacts=new SpriteRenderer[10];
        readonly List<SpriteRenderer> bumpers=new List<SpriteRenderer>();int heard;float lastClock=-1;bool attempted;
        public bool IsPreparing{get;private set;}public bool ArtworkLoaded=>artwork!=null;
        public Sprite PreviewArtwork=>artwork;
        void Start(){arena=GetComponent<ArenaController>();root=new GameObject("Mushroom grove presentation");root.transform.SetParent(arena.effectsRoot,false);material=new Material(arena.spriteMaterial);material.mainTexture=Texture2D.whiteTexture;
            floor=Make(root.transform,"Mushroom grove illustration",arena.circleSprite,-100);floor.color=new Color(.71f,.8f,.43f);Size(floor,40,30);BuildField();capMesh=CapMesh();
            for(int i=0;i<4;i++){
                mushrooms[i]=new GameObject("Spring mushroom").transform;mushrooms[i].SetParent(root.transform,false);
                shadows[i]=Make(mushrooms[i],"Soft ground shadow",arena.circleSprite,18);Size(shadows[i],1.65f,.52f);shadows[i].color=new Color(.23f,.26f,.09f,.22f);
                warnings[i]=Make(mushrooms[i],"Growing mushroom warning",arena.ringSprite,19);Size(warnings[i],2.4f);
                stems[i]=Make(mushrooms[i],"Cream mushroom stem",arena.circleSprite,29);Size(stems[i],.55f,.85f);stems[i].transform.localPosition=new Vector3(0,.32f,0);stems[i].color=new Color(1,.9f,.62f);
                caps[i]=new GameObject("Spotted spring cap").transform;caps[i].SetParent(mushrooms[i],false);caps[i].gameObject.AddComponent<MeshFilter>().sharedMesh=capMesh;var renderer=caps[i].gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=31;
                var outline=Line(caps[i],"Rounded cap outline",.035f,32,new Color(.42f,.22f,.13f));outline.positionCount=65;for(int k=0;k<=64;k++)outline.SetPosition(k,CapEdge(k*Mathf.PI/32));
                pops[i]=Make(mushrooms[i],"Spring burst",arena.ringSprite,33);
                for(int k=0;k<9;k++){spores[i,k]=Make(mushrooms[i],"Golden spore",arena.circleSprite,34);spores[i,k].color=new Color(1,.95f,.58f);}
            }
            for(int i=0;i<10;i++)impacts[i]=Make(root.transform,"Wall and launch pulse",arena.ringSprite,38);
            arena.network.Received+=Receive;Render();
        }
        void Receive(NetworkEnvelope e){if(e.type=="prepare")Prepare(e.mapId);}
        public void Prepare(string id){if(id!="mushroom"||root==null||IsPreparing||ArtworkLoaded)return;attempted=true;StartCoroutine(Load());}
        IEnumerator Load(){IsPreparing=true;using(var request=UnityWebRequestTexture.GetTexture(Application.streamingAssetsPath+"/Maps/mushroom-pitch-v1.png",true)){request.timeout=8;yield return request.SendWebRequest();if(request.result==UnityWebRequest.Result.Success){texture=DownloadHandlerTexture.GetContent(request);texture.wrapMode=TextureWrapMode.Clamp;artwork=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);floor.sprite=artwork;floor.color=Color.white;Size(floor,28,15.2f);}}IsPreparing=false;}
        SpriteRenderer Make(Transform parent,string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(parent,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;return r;}
        static void Size(SpriteRenderer r,float w,float h=0){r.transform.localScale=new Vector3(w/r.sprite.bounds.size.x,(h>0?h:w)/r.sprite.bounds.size.y,1);}
        LineRenderer Line(Transform parent,string name,float width,int order,Color c){var go=new GameObject(name);go.transform.SetParent(parent,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=false;l.startWidth=l.endWidth=width;l.startColor=l.endColor=c;l.numCapVertices=4;l.numCornerVertices=4;l.sortingOrder=order;return l;}
        void Path(float width,int order,Color c,params Vector2[] points){var l=Line(root.transform,"Field and soft perimeter",width,order,c);l.positionCount=points.Length;for(int i=0;i<points.Length;i++)l.SetPosition(i,ArenaSimulation.World(points[i].x,points[i].y));}
        void BuildField(){var chalk=new Color(1,.98f,.82f,.9f);Path(.065f,-70,chalk,new Vector2(80,55),new Vector2(1320,55),new Vector2(1320,705),new Vector2(80,705),new Vector2(80,55));Path(.065f,-70,chalk,new Vector2(700,55),new Vector2(700,705));
            Path(.065f,-70,chalk,new Vector2(80,170),new Vector2(220,170),new Vector2(220,590),new Vector2(80,590));Path(.065f,-70,chalk,new Vector2(1320,170),new Vector2(1180,170),new Vector2(1180,590),new Vector2(1320,590));
            var circle=new Vector2[65];for(int k=0;k<=64;k++)circle[k]=new Vector2(700+150*Mathf.Cos(k*Mathf.PI/32),380+150*Mathf.Sin(k*Mathf.PI/32));Path(.065f,-70,chalk,circle);
            void Edge(float x,float y,bool horizontal){var r=Make(root.transform,"Soft coral wall cushion",arena.circleSprite,-65);r.transform.localPosition=ArenaSimulation.World(x,y);Size(r,horizontal?1.2f:.3f,horizontal?.3f:1.2f);r.color=new Color(.92f,.49f,.36f,.85f);bumpers.Add(r);}
            for(float x=120;x<1320;x+=70)if(x<590||x>810){Edge(x,55,true);Edge(x,705,true);}
            for(float y=95;y<700;y+=70)if(y<270||y>490){Edge(80,y,false);Edge(1320,y,false);}
        }
        static Vector3 CapEdge(float t)=>new Vector3(Mathf.Cos(t)*.86f,.7f+Mathf.Sin(t)*(Mathf.Sin(t)>=0?.5f:.15f),0);
        Mesh CapMesh(){var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc){int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);colors.Add(ca);colors.Add(cb);colors.Add(cc);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);}
            for(int k=0;k<64;k++)Tri(new Vector3(-.12f,.87f,0),CapEdge(k*Mathf.PI/32),CapEdge((k+1)*Mathf.PI/32),new Color(1,.57f,.33f),new Color(.92f,.3f,.22f),new Color(.92f,.3f,.22f));
            foreach(var spot in new[]{new Vector3(-.46f,.82f,.12f),new Vector3(-.07f,1.02f,.15f),new Vector3(.4f,.88f,.13f),new Vector3(.64f,.67f,.08f)})for(int k=0;k<20;k++){float a=k*Mathf.PI/10,b=(k+1)*Mathf.PI/10;var c=new Color(1,.96f,.75f);Tri(new Vector3(spot.x,spot.y,0),new Vector3(spot.x+Mathf.Cos(a)*spot.z,spot.y+Mathf.Sin(a)*spot.z*.8f,0),new Vector3(spot.x+Mathf.Cos(b)*spot.z,spot.y+Mathf.Sin(b)*spot.z*.8f,0),c,c,c);}
            var mesh=new Mesh{name="Spotted cartoon mushroom"};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.uv=new Vector2[vertices.Count];mesh.RecalculateBounds();return mesh;
        }
        void LateUpdate(){if(arena!=null)Render();}
        public void Render(){var g=arena.Match;bool active=arena.InMatch&&g!=null&&g.mapId=="mushroom";root.SetActive(active);if(!active)return;if(!attempted)Prepare("mushroom");bool playing=g.phase=="playing"&&g.goalDelay<=0&&g.kickoff<=0;
            for(int i=0;i<4;i++){bool show=playing&&i<g.mushrooms.Count;mushrooms[i].gameObject.SetActive(show);if(!show)continue;var m=g.mushrooms[i];mushrooms[i].localPosition=ArenaSimulation.World(m.x,m.y);
                float grow=Mathf.SmoothStep(0,1,Mathf.Clamp01((m.age-.25f)/.95f)),pop=m.usedAt>=0?Mathf.Clamp01((m.age-m.usedAt)/.45f):-1;
                float squash=pop>=0?1-Mathf.Sin(pop*Mathf.PI*2)*.38f:1+Mathf.Sin(g.clock*2.5f+m.id)*.025f,fade=pop>=0?Mathf.Clamp01((1-pop)*1.5f):Mathf.Clamp01((11-m.age)/.8f);
                caps[i].localScale=new Vector3((2-squash)*grow,squash*grow,1)*fade;stems[i].transform.localScale=new Vector3(.55f*(2-squash)/stems[i].sprite.bounds.size.x,.85f*grow*squash/stems[i].sprite.bounds.size.y,1)*fade;
                shadows[i].color=new Color(.23f,.26f,.09f,.22f*grow*fade);warnings[i].enabled=m.age<1.2f;warnings[i].color=new Color(1,.83f,.25f,.4f+.25f*Mathf.Sin(m.age*15));
                pops[i].enabled=pop>=0;Size(pops[i],.6f+Mathf.Max(0,pop)*3.5f,.4f+Mathf.Max(0,pop)*2);pops[i].color=new Color(1,.93f,.55f,pop>=0?(1-pop)*.8f:0);
                for(int k=0;k<9;k++){var s=spores[i,k];s.enabled=pop>=0;if(pop<0)continue;float a=k*Mathf.PI*2/9+m.id,travel=Mathf.Sqrt(pop)*(1.1f+k%3*.2f);s.transform.localPosition=new Vector3(Mathf.Cos(a)*travel,Mathf.Sin(a)*travel*.6f+Mathf.Sin(pop*Mathf.PI)*.5f,0);Size(s,(.08f+k%3*.025f)*(1-pop));s.color=new Color(1,.92f,.57f,1-pop);}
            }
            int count=0;if(g.clock<lastClock)heard=0;lastClock=g.clock;
            foreach(var e in g.effects){if(e.type!="mushroom_wall"&&e.type!="mushroom_launch")continue;if(count<impacts.Length){var r=impacts[count++];r.enabled=playing;r.transform.localPosition=ArenaSimulation.World(e.x,e.y);Size(r,.4f+(1-Mathf.Clamp01(e.life/.5f))*2.7f);r.color=e.type=="mushroom_wall"?new Color(1,.62f,.42f,e.life*1.7f):new Color(1,.95f,.6f,e.life*1.7f);}
                if(e.id>heard){heard=e.id;UISound.Cue(e.type=="mushroom_wall"?"mushroom_wall":"mushroom_bounce");if(e.side==arena.LocalSide)arena.GetComponent<ArenaFeel>()?.Impact(false,.045f,25);}
            }for(int i=count;i<impacts.Length;i++)impacts[i].enabled=false;
        }
        void OnDestroy(){if(arena!=null)arena.network.Received-=Receive;if(root!=null)Destroy(root);if(material!=null)Destroy(material);if(capMesh!=null)Destroy(capMesh);if(artwork!=null)Destroy(artwork);if(texture!=null)Destroy(texture);}
    }
}
